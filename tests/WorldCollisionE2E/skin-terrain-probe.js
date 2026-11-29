// Build a 28 cm sculpted hill on the normal C# height field. The 12 cm
// step is a separate solid from the authored scene, with the usual step rays.
terrain.SetEdits(new Float64Array([0, 0, 1.65, 1.4, .28]));
{
    const groundMesh = BABYLON.MeshBuilder.CreateGround('terrain-test-hill',
        { width: 2.8, height: 2.8, subdivisions: 48, updatable: true }, scene);
    groundMesh.position.z = 1.65;
    const points = groundMesh.getVerticesData(BABYLON.VertexBuffer.PositionKind);
    const normals = groundMesh.getVerticesData(BABYLON.VertexBuffer.NormalKind);
    for (let i = 0; i < points.length; i += 3) {
        points[i + 1] = terrain.Height(points[i], points[i + 2] + 1.65);
    }
    BABYLON.VertexData.ComputeNormals(points, groundMesh.getIndices(), normals);
    groundMesh.updateVerticesData(BABYLON.VertexBuffer.PositionKind, points, true);
    groundMesh.updateVerticesData(BABYLON.VertexBuffer.NormalKind, normals);
    const material = new BABYLON.StandardMaterial('terrain-test-hill', scene);
    material.diffuseColor = new BABYLON.Color3(.43, .56, .45);
    groundMesh.material = material;
    groundMesh.isPickable = false;
}

globalThis.terrainProbe = (() => {
    let rows, rig, boots, meshes, sides, last, lift, weight;
    const p = BABYLON.Vector3.Zero();
    const positionKind = BABYLON.VertexBuffer.PositionKind;
    const step = authored.boxes.find(box => box.solid);
    const top = step.y + step.height / 2;

    function gaps(mesh, positions, side) {
        const matrix = mesh.computeWorldMatrix(true);
        let terrainGap = Infinity, stepGap = 1e3;
        const indices = side ?? meshes.get(mesh);
        for (const i of indices) {
            BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(
                positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2], matrix, p);
            terrainGap = Math.min(terrainGap, p.y - terrain.Height(p.x, p.z));
            if (Math.abs(p.x - step.x) <= step.width / 2 && Math.abs(p.z - step.z) <= step.depth / 2)
                stepGap = Math.min(stepGap, p.y - top);
        }
        return [terrainGap, stepGap];
    }

    function start() {
        rig = scene.skeletons.find(item => item.bones.length === 53);
        boots = rig && scene.meshes.find(mesh => mesh.skeleton === rig && mesh.material?.name === 'outfit-boots');
        if (rig && !boots) throw Error('Missing skinned boots');
        meshes = new Map();
        if (boots) {
            rig.prepare(true);
            const points = boots.getPositionData(true, false);
            const matrix = boots.computeWorldMatrix(true);
            const ankles = ['foot_l', 'foot_r'].map(name =>
                rig.bones.find(bone => bone.name === name).getTransformNode().computeWorldMatrix(true).getTranslation());
            sides = [[], []];
            for (const i of new Set(boots.getIndices())) {
                BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(points[i * 3], points[i * 3 + 1], points[i * 3 + 2], matrix, p);
                sides[BABYLON.Vector3.DistanceSquared(p, ankles[0]) < BABYLON.Vector3.DistanceSquared(p, ankles[1]) ? 0 : 1].push(i);
            }
        } else {
            for (const side of ['left', 'right']) {
                const shoe = scene.getMeshByName('player-shoe-' + side);
                meshes.set(shoe, [...new Set(shoe.getIndices())]);
            }
        }
        rows = [];
        last = -Infinity;
    }

    function sample(cpu, frameInterval) {
        if (!rows || !lift) return;
        const stamp = performance.now();
        if (stamp - last < 24) return;
        last = stamp;
        const { x, y, z } = player.position;
        const yaw = player.rotation.y;
        if (rig) rig.prepare(true);
        const vertices = boots && boots.getPositionData(true, false);
        const feet = ['left', 'right'].flatMap((side, i) => {
            const joint = rig
                ? rig.bones.find(bone => bone.name === 'foot_' + (i === 0 ? 'l' : 'r')).getTransformNode()
                : scene.getTransformNodeByName('player-ankle-' + side);
            const ankle = joint.computeWorldMatrix(true).getTranslation();
            const shoe = boots ?? scene.getMeshByName('player-shoe-' + side);
            const points = boots ? vertices : shoe.getVerticesData(positionKind);
            return [ankle.x, ankle.y, ankle.z, lift[i], ...gaps(shoe, points, sides?.[i])];
        });
        rows.push([x, y, z, yaw, weight, cpu, frameInterval, ...feet]);
    }

    return {
        start, sample, z: () => player.position.z, stature: () => playerBody.height,
        pose(left, right, gaitWeight) { lift = [left, right]; weight = gaitWeight; },
        finish() { const result = rows; rows = null; return result; }
    };
})();
