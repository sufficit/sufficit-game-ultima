(function (scope) {
    'use strict';

    scope.createGardenCarry = function (B, { getEngine, getPlayer, getFloor, obstacles, suspendObstacle, restoreObstacle, notice, getWorldTime, share }) {
        const candidates = new Map(), scattered = new Map(), relocations = new Map();
        const kinds = new Map();
        const eye = B.Vector3.Zero(), direction = B.Vector3.Zero(), handPosition = B.Vector3.Zero();
        const palms = [B.Vector3.Zero(), B.Vector3.Zero()], hollows = [], profiles = new Map();
        const PALM = .075, DAY = 86400000;
        const ray = new B.Ray(eye, direction);
        let target = null, attached = false, settled = false, posed = null, tended = 0;
        const mix = (from, to, weight) => B.Scalar.Lerp(from, to, weight);
        const kilos = new Intl.NumberFormat('pt-BR', { maximumFractionDigits: 2 });

        function register(mesh, resource) {
            // Workshop placements follow the shared world journal.
            if (!resource.scattered) return;
            if (!kinds.has(resource.asset)) kinds.set(resource.asset, getEngine().CarryKind(resource.asset));
            const kind = kinds.get(resource.asset);
            if (!kind) return;
            const box = (mesh.sourceMesh ?? mesh).getBoundingInfo().boundingBox;
            const halfX = box.extendSize.x * Math.abs(mesh.scaling.x), halfZ = box.extendSize.z * Math.abs(mesh.scaling.z);
            const height = box.extendSize.y * 2 * Math.abs(mesh.scaling.y);
            // A rooted plant comes out with its clod of earth: [radius, depth, kilograms].
            const root = kind === 2 ? getEngine().CarryRootBall(halfX, halfZ, height) : null;
            const massKg = getEngine().CarryMass(resource.asset, 2 * halfX, height, 2 * halfZ) + (root ? root[2] : 0);
            const grip = getEngine().CarryGripRadius(kind, gripReach(mesh, box), Math.min(halfX, halfZ));
            const item = { mesh, resource, kind, halfX, halfZ, height, massKg, root, grip, bottom: box.minimum.y * mesh.scaling.y };
            candidates.set(mesh, item);
            scattered.set(resource.id, item);
            mesh.onDisposeObservable.addOnce(() => {
                candidates.delete(mesh);
                if (scattered.get(resource.id) === item) scattered.delete(resource.id);
                if (target === item) end();
            });
            if (relocations.has(resource.id)) relocate(relocations.get(resource.id));
        }

        // Widest horizontal reach of the model around the height where the hands close, measured once per model.
        function gripReach(mesh, box) {
            const source = mesh.sourceMesh ?? mesh;
            if (!profiles.has(source)) {
                const positions = source.getVerticesData(B.VertexBuffer.PositionKind);
                const from = box.minimum.y + .18 * (box.maximum.y - box.minimum.y), to = box.minimum.y + .38 * (box.maximum.y - box.minimum.y);
                let reach = 0;
                for (let i = 0; positions && i < positions.length; i += 3) {
                    if (positions[i + 1] >= from && positions[i + 1] <= to) reach = Math.max(reach, Math.hypot(positions[i], positions[i + 2]));
                }
                profiles.set(source, reach);
            }
            return profiles.get(source) * Math.max(Math.abs(mesh.scaling.x), Math.abs(mesh.scaling.z)) || Infinity;
        }

        // Grass takes the bare soil back from the edge over real weeks of world time.
        function regrow() {
            const now = getWorldTime(), engine = getEngine();
            for (let i = hollows.length - 1; i >= 0; i--) {
                const { mesh, radius, since } = hollows[i];
                const bare = mesh.isDisposed() ? 0 : engine.CarryBarePatch(radius, (now - since) / DAY);
                if (bare > 0) { mesh.scaling.setAll(bare / radius); continue; }
                mesh.dispose();
                hollows.splice(i, 1);
            }
            return hollows.map(({ mesh, radius }) => radius * mesh.scaling.x);
        }

        let soil = null;
        function soilMaterial(scene) {
            if (soil) return soil;
            soil = new B.PBRMaterial('garden-root-soil', scene);
            soil.albedoColor = new B.Color3(.40, .27, .17).toLinearSpace();
            soil.metallic = 0;
            soil.roughness = .96;
            return soil;
        }

        // The clod travels with the plant from then on.
        function rootBall(item) {
            const { mesh, root: [radius, depth], bottom } = item, scale = mesh.scaling;
            const ball = B.MeshBuilder.CreateSphere('garden-root-ball', { diameter: 2, segments: 8 }, mesh.getScene());
            ball.parent = mesh;
            ball.scaling.set(radius / Math.abs(scale.x), depth / Math.abs(scale.y), radius / Math.abs(scale.z));
            ball.position.set(0, (bottom - depth * .45) / scale.y, 0);
            item.rootBall = dress(ball, mesh);
        }

        // The ground keeps the hollow the plant left: { x, y, z, r } and the world time it came out.
        function bare(item, origin, since) {
            item.hollow?.dispose();
            const hollow = B.MeshBuilder.CreateDisc('garden-root-hollow', { radius: origin.r, tessellation: 14 }, item.mesh.getScene());
            hollow.rotation.x = Math.PI / 2;
            hollow.position.set(origin.x, origin.y, origin.z);
            item.hollow = dress(hollow, item.mesh);
            item.origin = origin;
            hollows.push({ mesh: hollow, radius: origin.r, since });
            item.mesh.onDisposeObservable.addOnce(() => hollow.dispose());
        }

        function dress(part, mesh) {
            part.material = soilMaterial(mesh.getScene());
            part.layerMask = mesh.layerMask;
            part.isPickable = false;
            return part;
        }

        function uproot(item) {
            const { mesh, root: [radius], bottom } = item;
            rootBall(item);
            bare(item, { x: mesh.position.x, y: mesh.position.y + bottom + .012, z: mesh.position.z, r: radius * 1.25 }, getWorldTime());
        }

        // Shared world record of a carried object: where it stands now and the bare soil it left.
        function relocate(op) {
            relocations.set(op.id, op);
            const item = scattered.get(op.id);
            if (!item || item === target) return false;
            const { mesh, resource } = item;
            if (op.hollow && !(item.shared === op.hollow.at)) {
                item.shared = op.hollow.at;
                bare(item, op.hollow, op.hollow.at * 1000);
            }
            if (item.root && !item.rootBall) rootBall(item);
            resource.detached = true;
            if (mesh.position.x === op.x && mesh.position.y === op.y && mesh.position.z === op.z && mesh.rotation.y === op.rot) return true;
            const obstacle = suspendObstacle(mesh);
            mesh.position.set(op.x, op.y, op.z);
            mesh.rotation.set(0, op.rot, 0);
            mesh.computeWorldMatrix(true);
            restoreObstacle(mesh, obstacle);
            return true;
        }

        function setRelocations(edits) {
            for (const op of edits ?? []) if (op.kind === 'relocate') relocate(op);
            regrow();
        }
        function end() {
            if (target) target.resource.carrying = false;
            target = null;
            attached = settled = false;
            for (const shoulder of posed?.shoulders ?? []) shoulder.rotation.y = 0;
            posed = null;
            getEngine().EndCarry();
        }
        function clearPath(mesh, origin, point) {
            eye.set(origin.x, origin.y + .74, origin.z);
            point.subtractToRef(eye, direction);
            ray.length = direction.length() - .04;
            if (ray.length <= 0) return true;
            direction.normalize();
            for (const other of obstacles.keys()) {
                if (other === mesh || !other.isEnabled()) continue;
                if (ray.intersectsMesh(other, false).hit) return false;
            }
            return true;
        }
        function select(player) {
            const items = [], values = [];
            const origin = player.position;
            for (const item of candidates.values()) {
                const { mesh, halfX, halfZ, height } = item;
                if (!mesh.isEnabled() || !mesh.isVisible ||
                    Math.abs(mesh.position.x - origin.x) > 2 || Math.abs(mesh.position.z - origin.z) > 2) continue;
                mesh.computeWorldMatrix(true);
                const center = mesh.getBoundingInfo().boundingBox.centerWorld;
                items.push({ item, center });
                values.push(center.x, center.y, center.z, Math.max(halfX, halfZ), Math.max(2 * halfX, 2 * halfZ, height), height, item.kind);
            }
            const engine = getEngine();
            const packed = Float64Array.from(values);
            for (;;) {
                const index = engine.SelectCarryObject(origin.x, origin.y, origin.z, player.rotation.y, packed);
                if (index < 0) return null;
                const { item, center } = items[index];
                if (clearPath(item.mesh, origin, center)) return item;
                packed[index * 7 + 6] = 0;
            }
        }

        function drop(player) {
            if (!settled) return;
            const engine = getEngine();
            const { halfX, halfZ, height, bottom } = target;
            const { x, y, z } = player.position;
            const site = engine.CarryDropSite(x, z, player.rotation.y, halfX, halfZ);
            const [px, pz, yaw, hx, hz] = site;
            const ground = [getFloor(px, pz), getFloor(px - hx, pz - hz), getFloor(px + hx, pz - hz),
                getFloor(px - hx, pz + hz), getFloor(px + hx, pz + hz)];
            const floor = engine.CarryDropHeight(site, height, y, Float64Array.from(ground), obstacleBounds(px, pz, hx, hz));
            if (!Number.isFinite(floor)) {
                notice('Não há espaço para colocar o objeto aqui.');
                return;
            }
            // The journal keeps millimetres; placing the same values keeps every client identical.
            const { resource, origin } = target, spot = [px, floor - bottom, pz].map(value => Math.round(value * 1000) / 1000);
            place(spot[0], spot[1], spot[2], yaw, true);
            // Everyone sees the object where it was put down, and the soil a plant left bare.
            sharePosition(resource, origin, ...spot, yaw);
            notice('Objeto colocado no chão.');
        }
        function place(x, y, z, yaw, detached) {
            const { mesh, resource } = target;
            mesh.position.set(x, y, z);
            mesh.rotation.set(0, yaw, 0);
            mesh.computeWorldMatrix(true);
            mesh.isPickable = target.pickable;
            resource.detached = detached;
            restoreObstacle(mesh, target.obstacle);
            end();
        }
        function toggle() {
            const player = getPlayer(), engine = getEngine();
            if (target?.dragging) { releaseDrag(); return; }
            if (!engine.CanHandleCarry()) {
                notice('Apoie os pés no chão para manusear o objeto.');
                return;
            }
            if (target) { drop(player); return; }
            const item = select(player);
            if (!item) {
                notice('Aproxime-se e vire para um objeto que possa carregar.');
                return;
            }
            const kind = item.resource.detached ? 1 : item.kind;
            const effort = engine.BeginCarry(kind, item.massKg, item.grip);
            const weight = kilos.format(item.massKg) + ' kg';
            if (effort < 0) {
                if (kind === 1 && obstacles.has(item.mesh) && beginDrag(engine, player, item)) {
                    notice(item.resource.item + ' · ≈ ' + weight + '. Avance para empurrar ou recue para puxar. Aperte o mesmo botão para soltar.');
                    return;
                }
                notice(item.resource.item + ' pesa cerca de ' + weight + ' e está pesado demais para levantar.');
                return;
            }
            target = item;
            // A second lift of the same object starts from its own reach, not from the last settled pose.
            target.closure = target.settledPose = null;
            target.resource.carrying = true;
            target.effort = effort;
            const action = kind === 2 ? 'Arrancando ' : 'Pegando ';
            notice(action + target.resource.item + ' · ≈ ' + weight + ' · esforço ' + Math.round(effort * 100) + '%');
        }
        function beginDrag(engine, player, item) {
            const { mesh, halfX, halfZ } = item;
            const { x, z } = mesh.position;
            if (!engine.BeginGardenDrag(item.massKg, x, z, mesh.rotation.y, halfX, halfZ, player.position.x, player.position.z)) return false;
            target = Object.assign(item, { dragging: true, dragMoved: false, dragPose: engine.GardenDragPose(), effort: null });
            target.resource.carrying = true;
            target.pickable = mesh.isPickable;
            mesh.isPickable = false;
            target.obstacle = suspendObstacle(mesh);
            attached = true;
            return true;
        }
        function moveDrag(player, delta, fx, fz, inputX, inputZ, tunnels) {
            if (!target?.dragging) return null;
            const engine = getEngine();
            if (!engine.CanHandleCarry()) { releaseDrag(); return 0; }
            const { mesh, halfX, halfZ, height, bottom } = target;
            const { x, y, z } = player.position;
            const yaw = mesh.rotation.y, radius = halfX + halfZ + .10;
            const frame = engine.MoveGardenDrag(x, y, z, mesh.position.x, mesh.position.z, yaw,
                halfX, halfZ, height, mesh.position.y + bottom, fx, fz, inputX, inputZ, delta, tunnels,
                inputX || inputZ ? obstacleBounds(mesh.position.x, mesh.position.z, radius, radius) : emptyBounds);
            const pose = target.dragPose, [dx, dz, baseY, facing, objectDx, objectDz, turn] = frame;
            pose[1] = frame[7];  // Torso
            pose[2] = frame[8];  // Shoulder
            pose[3] = frame[9];  // Elbow
            pose[7] = frame[10]; // Finger curl
            player.rotation.y = facing;
            if (dx || dz) {
                player.position.x += dx;
                player.position.z += dz;
                mesh.rotation.y += turn;
                mesh.position.set(mesh.position.x + objectDx, baseY - bottom, mesh.position.z + objectDz);
                target.dragMoved = true;
            }
            return Math.hypot(dx, dz);
        }
        function releaseDrag() {
            const { mesh, resource, origin, dragMoved } = target, yaw = mesh.rotation.y;
            const spot = mesh.position;
            const [x, y, z] = dragMoved ? spot.asArray().map(value => Math.round(value * 1000) / 1000) : spot.asArray();
            target.dragging = false;
            place(x, y, z, yaw, resource.detached || dragMoved);
            if (dragMoved) sharePosition(resource, origin, x, y, z, yaw);
            notice('Objeto solto.');
        }
        const emptyBounds = new Float64Array();
        function obstacleBounds(x, z, hx, hz) {
            const values = [];
            for (const [mesh, { minimumWorld: min, maximumWorld: max }] of obstacles) {
                if (mesh.isEnabled() && min.x < x + hx && max.x > x - hx && min.z < z + hz && max.z > z - hz)
                    values.push(min.x, max.x, min.z, max.z, min.y, max.y);
            }
            return Float64Array.from(values);
        }
        function sharePosition(resource, origin, x, y, z, yaw) {
            share?.({ action: 'relocate', id: resource.id, asset: resource.asset, x, y, z, rot: yaw, hollow: origin ?? undefined });
        }
        const at = node => (node.computeWorldMatrix(true), node.absolutePosition);
        // Palm centre and shoulder of the drawn body when it has one; the rig's forearm line otherwise.
        function palm(rig, side) {
            const hand = rig.skinHands?.[side];
            if (hand) {
                hand.knuckle ??= hand.getChildTransformNodes(true).find(node => node.name.startsWith('middle_01'));
                return at(hand.knuckle).addToRef(at(hand), palms[side]).scaleInPlace(.5);
            }
            const elbow = at(rig.elbows[side]), wrist = at(rig.wrists[side]);
            return wrist.subtractToRef(elbow, palms[side]).normalize().scaleInPlace(PALM).addInPlace(wrist);
        }
        const shoulderOf = (rig, side) => at(rig.skinHands?.[side]?.parent.parent ?? rig.shoulders[side]);

        // Turn each shoulder until its palm rests on the object instead of hanging beside it.
        function closeHands(rig, weight, palmHalf) {
            const yaw = rig.root.rotation.y, sin = Math.sin(yaw), cos = Math.cos(yaw), engine = getEngine();
            const left = shoulderOf(rig, 0), right = shoulderOf(rig, 1);
            const shoulderHalf = Math.hypot(right.x - left.x, right.z - left.z) * .5;
            for (let side = 0; side < 2; side++) {
                const origin = side === 0 ? left : right, sign = side === 0 ? 1 : -1;
                const { x, z } = palm(rig, side), dx = x - origin.x, dz = z - origin.z;
                const closure = engine.CarryGripClosure(sign * (dx * cos - dz * sin), dx * sin + dz * cos,
                    target.closure[side] * sign, shoulderHalf, palmHalf);
                target.closure[side] = sign * closure * weight;
            }
        }
        function applyPose(rig, delta) {
            if (hollows.length && ++tended >= 600) { tended = 0; regrow(); }
            if (!target || rig.wrists.length !== 2) return;
            if (!target.mesh.isEnabled()) { end(); return; }
            const pose = target.dragging ? target.dragPose : target.settledPose ?? getEngine().AdvanceCarry(delta);
            const [join, bend, shoulder, elbow, blend, lift, wristPitch, curl, close, palmHalf] = pose;
            posed = rig;
            target.closure ??= [0, 0];
            rig.upper.rotation.x += bend;
            for (let side = 0; side < 2; side++) {
                const upper = rig.shoulders[side], lower = rig.elbows[side], wrist = rig.wrists[side];
                upper.rotation.x = mix(upper.rotation.x, shoulder, blend);
                lower.rotation.x = mix(lower.rotation.x, elbow, blend);
                wrist.rotation.x = mix(wrist.rotation.x, wristPitch, blend);
                if (rig.skinMotion) {
                    for (let joint = 0; joint < 3; joint++) {
                        const index = side * 3 + joint;
                        rig.skinMotion.fingerAngles[index] = mix(rig.skinMotion.fingerAngles[index], curl, blend);
                    }
                }
            }
            if (target.dragging) return false;
            if (!settled) closeHands(rig, close, palmHalf);
            rig.shoulders[0].rotation.y = target.closure[0];
            rig.shoulders[1].rotation.y = target.closure[1];
            if (!join) return true;
            const { mesh, halfX, halfZ, height, bottom } = target;
            if (!attached) {
                target.liftFrom = mesh.position.clone();
                target.yawFrom = mesh.rotation.y;
                target.pickable = mesh.isPickable;
                mesh.isPickable = false;
                target.obstacle = suspendObstacle(mesh);
                target.uprooted = !!target.root && !target.rootBall;
                if (target.uprooted) uproot(target);
                attached = true;
            }
            // The object sits between the palms. Only a deep one is pushed out to clear the chest.
            const a = palm(rig, 0), b = palm(rig, 1), yaw = rig.root.rotation.y;
            const outside = Math.max(0, Math.min(halfX, halfZ) - .22);
            target.gap = Math.hypot(a.x - b.x, a.z - b.z) * .5 - target.grip;
            handPosition.set((a.x + b.x) * .5 + Math.sin(yaw) * outside, (a.y + b.y) * .5 - height * .28 - bottom,
                (a.z + b.z) * .5 + Math.cos(yaw) * outside);
            B.Vector3.LerpToRef(target.liftFrom, handPosition, lift, mesh.position);
            const angle = yaw + (halfZ > halfX ? Math.PI / 2 : 0) - target.yawFrom;
            mesh.rotation.set(0, target.yawFrom + lift * Math.atan2(Math.sin(angle), Math.cos(angle)), 0);
            mesh.computeWorldMatrix(true);
            if (!settled && lift >= 1) {
                target.settledPose = pose;
                settled = true;
            }
            return !settled;
        }

        function interrupt() {
            if (!target) return;
            if (target.dragging) { releaseDrag(); return; }
            if (!attached) { end(); return; }
            const { x, y, z } = target.liftFrom;
            // Put back before it was carried away: the plant is in the ground again.
            if (target.uprooted) {
                target.rootBall.dispose();
                target.hollow.dispose();
                target.rootBall = target.hollow = target.origin = null;
            }
            place(x, y, z, target.yawFrom, target.resource.detached);
        }

        return { groundLoad: () => target?.dragging ? target.mesh : null, register, toggle, moveDrag, applyPose, interrupt, active: () => target !== null, barePatches: regrow, relocate, setRelocations,
            status: () => target && { id: target.resource.id, asset: target.resource.asset, attached,
                dragging: !!target.dragging, massKg: target.massKg, effort: target.effort, rootBall: !!target.rootBall,
                grip: target.grip, handGap: target.gap } };
    };
})(globalThis);
