// Apply the engine's arm targets after retargeting the visible skin. Anchors stay in mesh space.
globalThis.createGardenPalmContact = function (B, getEngine, getContactPoint) {
    const input = new Float64Array(30), differences = new Float64Array(6);
    const scratch = () => B.Vector3.Zero();
    const inverse = new B.Matrix(), from = scratch(), to = scratch(), point = scratch(), desired = scratch();
    const delta = new B.Quaternion(), local = new B.Quaternion();
    const at = node => (node.computeWorldMatrix(true), node.absolutePosition);
    let mesh, skin, arms, anchors, errors, fallback, enabled = false, markers = [];
    let label, texture, lastReading, impactDot, turnArrow;
    function restore() {
        if (fallback) for (const [joint, rotation] of fallback) joint.rotation.copyFrom(rotation);
    }
    function hide() {
        for (const marker of markers) marker.dispose(false, true);
        markers = [];
        impactDot?.dispose(false, true);
        turnArrow?.dispose();
        impactDot = turnArrow = null;
        label?.dispose(false, true);
        label = texture = lastReading = null;
    }
    function clear() { mesh = skin = arms = anchors = errors = fallback = null; hide(); }

    function palm(rig, side) {
        const hand = rig.skinHands?.[side];
        if (!hand) {
            const wrist = at(rig.wrists[side]);
            return wrist.subtractToRef(at(rig.elbows[side]), point).normalize().scaleInPlace(.075).addInPlace(wrist);
        }
        hand.knuckle ??= hand.getChildTransformNodes(true).find(node => node.name.startsWith('middle_01'));
        const wrist = at(hand);
        return hand.knuckle ? at(hand.knuckle).addToRef(wrist, point).scaleInPlace(.5) : point.copyFrom(wrist);
    }

    function bind(arms) {
        const source = mesh.sourceMesh ?? mesh;
        const vertices = source.getVerticesData(B.VertexBuffer.PositionKind), indices = source.getIndices();
        if (!vertices?.length || !indices?.length) return [];
        mesh.computeWorldMatrix(true).invertToRef(inverse);
        const query = new Float64Array(9);
        const picked = getContactPoint();
        const center = picked && B.Vector3.TransformCoordinates(picked, mesh.getWorldMatrix());
        const shoulders = center && B.Vector3.Center(at(arms[0][0]), at(arms[1][0]));
        for (let side = 0; side < 2; side++) {
            // Query the near side of the load at a comfortable hand height. On an
            // irregular log both shoulders otherwise select the same elevated knot.
            point.copyFrom(at(arms[side][0]));
            const box = mesh.getBoundingInfo().boundingBox;
            if (center) {
                point.subtractInPlace(shoulders).addInPlace(center);
            } else {
                point.y = Math.min(point.y - .28, box.maximumWorld.y - .25 * (box.maximumWorld.y - box.minimumWorld.y));
            }
            B.Vector3.TransformCoordinatesToRef(point, inverse, point);
            point.toArray(query, side * 3);
        }
        mesh.absoluteScaling.toArray(query, 6);
        const values = getEngine().GardenPalmAnchors(Float64Array.from(vertices), Int32Array.from(indices), query);
        return values.every(Number.isFinite) ? [B.Vector3.FromArray(values), B.Vector3.FromArray(values, 3)] : [];
    }

    // Aim in joint space so mirrored glTF transforms keep the correct bending direction.
    function aim(node, endpoint, goal) {
        node.computeWorldMatrix(true).invertToRef(inverse);
        B.Vector3.TransformCoordinatesToRef(endpoint, inverse, from);
        B.Vector3.TransformCoordinatesToRef(goal, inverse, to);
        if (from.lengthSquared() < 1e-10 || to.lengthSquared() < 1e-10) return;
        B.Quaternion.FromUnitVectorsToRef(from.normalize(), to.normalize(), delta);
        const q = node.rotationQuaternion;
        if (q) q.multiplyInPlace(delta);
        else {
            B.Quaternion.FromEulerVectorToRef(node.rotation, local);
            local.multiplyInPlace(delta).toEulerAnglesToRef(node.rotation);
        }
    }

    function marker(scene, name, diameter, color) {
        const m = B.MeshBuilder.CreateSphere(name, {diameter, segments: 6}, scene);
        m.isPickable = false;
        m.renderingGroupId = 2;
        m.material = new B.StandardMaterial(name, scene);
        m.material.wireframe = name === 'Contato da palma';
        m.material.disableLighting = true;
        m.material.emissiveColor = color;
        return m;
    }
    function drawImpact(scene) {
        const [hit, x, y, z, turn] = getEngine().GardenDragImpact();
        if (hit && !impactDot) {
            impactDot = marker(scene, 'Impacto da carga', .07, new B.Color3(1, .25, .1));
            const arc = [];
            for (let i = 0; i <= 10; i++) {
                const angle = i * .15;
                arc.push(new B.Vector3(.22 * Math.sin(angle), .04, .22 * Math.cos(angle)));
            }
            arc.push(new B.Vector3(.17, .04, .065), arc[10], new B.Vector3(.26, .04, .075));
            turnArrow = B.MeshBuilder.CreateLines('Sentido do giro', { points: arc }, scene);
            turnArrow.isPickable = false;
            turnArrow.renderingGroupId = 2;
            turnArrow.color = impactDot.material.emissiveColor;
        }
        if (!impactDot) return;
        impactDot.setEnabled(!!hit);
        turnArrow.setEnabled(!!hit && turn !== 0);
        impactDot.position.set(x, y, z);
        turnArrow.position.copyFrom(impactDot.position);
        turnArrow.scaling.x = Math.sign(turn) || 1;
    }

    function update(rig, load) {
        if (!load || !rig?.wrists?.length) { if (mesh) clear(); return; }
        const hands = rig.skinHands;
        if (load !== mesh || skin !== hands) {
            clear();
            mesh = load;
            skin = hands;
            arms = hands ? hands.map(hand => [hand.parent.parent, hand.parent]) :
                rig.shoulders.map((shoulder, i) => [shoulder, rig.elbows[i]]);
            if (!hands) fallback = [rig.upper, ...arms.flat()].map(joint => [joint, scratch()]);
            anchors = bind(arms);
        }
        if (fallback) for (const [joint, rotation] of fallback) rotation.copyFrom(joint.rotation);
        if (!anchors.length) return;
        const world = mesh.computeWorldMatrix(true);
        for (let side = 0; side < 2; side++) {
            const offset = side * 15;
            at(arms[side][0]).toArray(input, offset);
            at(arms[side][1]).toArray(input, offset + 3);
            palm(rig, side).toArray(input, offset + 6);
            B.Vector3.TransformCoordinatesToRef(anchors[side], world, point).toArray(input, offset + 9);
            const sign = side ? 1 : -1, yaw = rig.root.rotation.y;
            point.set(sign * Math.cos(yaw), -.2, -sign * Math.sin(yaw)).toArray(input, offset + 12);
        }
        const spine = rig.contactSpine ?? rig.upper, pivot = at(spine), yaw = rig.root.rotation.y;
        const bend = getEngine().GardenPalmBrace(input, pivot.x, pivot.y, pivot.z, yaw);
        if (bend > 0) {
            point.copyFrom(pivot); point.y += 1;
            desired.set(pivot.x + Math.sin(yaw) * Math.sin(bend), pivot.y + Math.cos(bend), pivot.z + Math.cos(yaw) * Math.sin(bend));
            aim(spine, point, desired);
            for (let side = 0; side < 2; side++) {
                const offset = side * 15;
                at(arms[side][0]).toArray(input, offset);
                at(arms[side][1]).toArray(input, offset + 3);
                palm(rig, side).toArray(input, offset + 6);
            }
        }
        const solved = getEngine().SolveGardenPalms(input);
        for (let side = 0; side < 2; side++) {
            const [shoulder, elbow] = arms[side];
            aim(shoulder, at(elbow), desired.fromArray(solved, side * 6));
            aim(elbow, palm(rig, side), desired.fromArray(solved, side * 6 + 3));
            if (!enabled) continue;
            desired.fromArray(input, side * 15 + 9);
            const actual = palm(rig, side);
            const scene = mesh.getScene(), i = side * 2;
            markers[i] ??= marker(scene, 'Contato da palma', .022, new B.Color3(.1, 1, 1));
            markers[i+1] ??= marker(scene, 'Apoio na superfície', .013, new B.Color3(1, .65, .05));
            markers[i].position.copyFrom(actual);
            markers[i+1].position.copyFrom(desired);
            actual.subtractToRef(desired, from).toArray(differences, side * 3);
        }
        if (enabled) {
            errors = getEngine().MeasureGardenPalms(differences);
            const scene = mesh.getScene();
            drawImpact(scene);
            if (!label) {
                label = B.MeshBuilder.CreatePlane('Distância das palmas', { width: .44, height: .085 }, scene);
                label.isPickable = false;
                label.billboardMode = B.Mesh.BILLBOARDMODE_ALL;
                label.renderingGroupId = 2;
                texture = new B.DynamicTexture('Erros em centímetros', { width: 384, height: 72 }, scene, false);
                texture.hasAlpha = true;
                label.material = new B.StandardMaterial('Leitura das palmas', scene);
                label.material.diffuseTexture = texture;
                label.material.disableLighting = true;
                label.material.emissiveColor = B.Color3.White();
                label.material.useAlphaFromDiffuseTexture = true;
            }
            B.Vector3.CenterToRef(markers[1].position, markers[3].position, label.position);
            // Keep the diagnostic readable as the player zooms the camera.
            const camera = scene.activeCamera;
            const distance = B.Vector3.Distance(label.position, camera.globalPosition);
            const visibleHeight = 2 * distance * Math.tan(camera.fov * .5);
            label.scaling.setAll(Math.max(1, visibleHeight * .031 / .085));
            label.position.y += .08 + .06 * label.scaling.y;
            const reading = 'E ' + errors[0].toFixed(1) + ' cm   D ' + errors[1].toFixed(1) + ' cm';
            if (lastReading !== reading) {
                texture.drawText(reading, null, 49, '32px sans-serif', 'white', 'rgba(22,28,32,.85)', true);
                lastReading = reading;
            }
        }
    }
    return { slide(frame) {
        if (anchors?.length) { anchors[0].fromArray(frame, 12); anchors[1].fromArray(frame, 15); }
    }, update, restore, errors: () => errors ? Array.from(errors) : null, debug(value) {
        if (typeof value === 'boolean') { enabled = value; if (!enabled) { hide(); errors = null; } }
        return enabled;
    } };
};

// Locate a reachable contact on scattered garden resources.
globalThis.createGardenContactSelector = function (B, candidates, obstacles, getEngine) {
    const eye = B.Vector3.Zero(), direction = B.Vector3.Zero();
    const ray = new B.Ray(eye, direction);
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
    function select(player, hit) {
        const items = [], values = [];
        const origin = player.position;
        for (const item of candidates.values()) {
            const { mesh, halfX, halfZ, height } = item;
            if (hit && mesh !== hit.pickedMesh) continue;
            if (!mesh.isEnabled() || !mesh.isVisible ||
                Math.abs(mesh.position.x - origin.x) > halfX + halfZ + 2 || Math.abs(mesh.position.z - origin.z) > halfX + halfZ + 2) continue;
            mesh.computeWorldMatrix(true);
            const box = mesh.getBoundingInfo().boundingBox;
            // For the interaction key, project the character onto the oriented footprint.
            // A pointer supplies the exact triangle hit in world coordinates.
            const local = B.Vector3.TransformCoordinates(origin, mesh.getWorldMatrix().clone().invert());
            local.x = B.Scalar.Clamp(local.x, box.minimum.x, box.maximum.x);
            local.z = B.Scalar.Clamp(local.z, box.minimum.z, box.maximum.z);
            local.y = box.center.y;
            const point = hit?.pickedPoint ?? B.Vector3.TransformCoordinates(local, mesh.getWorldMatrix());
            items.push({ item, point });
            values.push(point.x, point.y, point.z, 0, Math.max(2 * halfX, 2 * halfZ, height), height, item.kind);
        }
        const engine = getEngine();
        const packed = Float64Array.from(values);
        for (;;) {
            const yaw = hit ? Math.atan2(hit.pickedPoint.x - origin.x, hit.pickedPoint.z - origin.z) : player.rotation.y;
            const index = engine.SelectCarryObject(origin.x, origin.y, origin.z, yaw, packed);
            if (index < 0) return null;
            const { item, point } = items[index];
            if (clearPath(item.mesh, origin, point)) return { item, point };
            packed[index * 7 + 6] = 0;
        }
    }
    return select;
};
