(function (scope) {
    'use strict';

    scope.createGardenCarry = function (B, { getEngine, getPlayer, getFloor, obstacles, suspendObstacle, restoreObstacle, notice }) {
        const candidates = new Map();
        const kinds = new Map();
        const eye = B.Vector3.Zero(), direction = B.Vector3.Zero(), handPosition = B.Vector3.Zero();
        const ray = new B.Ray(eye, direction);
        let target = null, attached = false, settled = false;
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
            const item = { mesh, resource, kind, halfX, halfZ, height, massKg, root, bottom: box.minimum.y * mesh.scaling.y };
            candidates.set(mesh, item);
            mesh.onDisposeObservable.addOnce(() => {
                candidates.delete(mesh);
                if (target === item) end();
            });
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

        // The clod travels with the plant from then on. The ground keeps the hollow it left.
        function uproot(item) {
            const { mesh, root: [radius, depth], bottom } = item;
            const scene = mesh.getScene(), scale = mesh.scaling;
            const ball = B.MeshBuilder.CreateSphere('garden-root-ball', { diameter: 2, segments: 8 }, scene);
            ball.parent = mesh;
            ball.scaling.set(radius / Math.abs(scale.x), depth / Math.abs(scale.y), radius / Math.abs(scale.z));
            ball.position.set(0, (bottom - depth * .45) / scale.y, 0);
            const hollow = B.MeshBuilder.CreateDisc('garden-root-hollow', { radius: radius * 1.25, tessellation: 14 }, scene);
            hollow.rotation.x = Math.PI / 2;
            hollow.position.set(mesh.position.x, mesh.position.y + bottom + .012, mesh.position.z);
            for (const part of [ball, hollow]) {
                part.material = soilMaterial(scene);
                part.layerMask = mesh.layerMask;
                part.isPickable = false;
            }
            item.rootBall = ball;
            item.hollow = hollow;
            mesh.onDisposeObservable.addOnce(() => hollow.dispose());
        }

        function end() {
            if (target) target.resource.carrying = false;
            target = null;
            attached = settled = false;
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
            const bounds = [];
            for (const [other, obstacle] of obstacles) {
                if (!other.isEnabled()) continue;
                const { minimumWorld: min, maximumWorld: max } = obstacle;
                bounds.push(min.x, max.x, min.z, max.z, min.y, max.y);
            }
            const floor = engine.CarryDropHeight(site, height, y, Float64Array.from(ground), Float64Array.from(bounds));
            if (!Number.isFinite(floor)) {
                notice('Não há espaço para colocar o objeto aqui.');
                return;
            }
            place(px, floor - bottom, pz, yaw, true);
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
            const effort = engine.BeginCarry(kind, item.massKg);
            const weight = kilos.format(item.massKg) + ' kg';
            if (effort < 0) {
                notice(item.resource.item + ' pesa cerca de ' + weight + ' e está pesado demais para levantar.');
                return;
            }
            target = item;
            target.resource.carrying = true;
            target.effort = effort;
            const action = kind === 2 ? 'Arrancando ' : 'Pegando ';
            notice(action + target.resource.item + ' · ≈ ' + weight + ' · esforço ' + Math.round(effort * 100) + '%');
        }

        function applyPose(rig, delta) {
            if (!target || rig.wrists.length !== 2) return;
            if (!target.mesh.isEnabled()) { end(); return; }
            const pose = target.settledPose ?? getEngine().AdvanceCarry(delta);
            const [join, bend, shoulder, elbow, blend, lift, wristPitch, curl] = pose;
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
            const [left, right] = rig.wrists;
            left.computeWorldMatrix(true);
            right.computeWorldMatrix(true);
            const a = left.absolutePosition, b = right.absolutePosition, yaw = rig.root.rotation.y;
            const outside = Math.min(.16, Math.min(halfX, halfZ) * .32);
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
            if (!attached) { end(); return; }
            const { x, y, z } = target.liftFrom;
            // Put back before it was carried away: the plant is in the ground again.
            if (target.uprooted) {
                target.rootBall.dispose();
                target.hollow.dispose();
                target.rootBall = target.hollow = null;
            }
            place(x, y, z, target.yawFrom, target.resource.detached);
        }

        return { register, toggle, applyPose, interrupt, active: () => target !== null,
            status: () => target && { id: target.resource.id, asset: target.resource.asset, attached,
                massKg: target.massKg, effort: target.effort, rootBall: !!target.rootBall } };
    };
})(globalThis);
