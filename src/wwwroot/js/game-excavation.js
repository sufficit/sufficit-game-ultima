// Rendering adapter for the engine's metre-based excavation records.
(function (root) {
    root.createGardenExcavation = function (B, scene, track) {
        const chunks = new WeakMap(), materials = [], prototypes = [];
        const assets = ['', 'stone.pebble', 'ore.iron', 'ore.copper'];
        const colors = [[.11,.32,.33], [.45,.41,.34], [.40,.22,.13], [.52,.31,.18]];
        function material(kind) {
            if (materials[kind]) return materials[kind];
            const mat = new B.StandardMaterial('excavation-' + kind, scene);
            mat.diffuseColor.set(...colors[kind]);
            const gloss = kind === 1 ? .08 : .32;
            mat.specularColor.set(gloss, gloss, gloss);
            if (!kind) { mat.alpha = .65; mat.backFaceCulling = false; }
            return materials[kind] = mat;
        }
        return function rebuild(ground, records) {
            const old = chunks.get(ground);
            if (old) {
                ground.onDisposeObservable.remove(old.observer);
                old.group.dispose();
                chunks.delete(ground);
            }
            if (!records.length) return;
            const group = new B.TransformNode('excavation', scene);
            const observer = ground.onDisposeObservable.addOnce(() => group.dispose());
            chunks.set(ground, {group, observer});
            const positions = [], indices = [];
            for (let i = 0; i < records.length; i += 6) {
                const kind = records[i], x = records[i+1], y = records[i+2], z = records[i+3];
                const size = records[i+4], layer = records[i+5];
                if (!kind) {
                    const k = positions.length / 3, w = size / 2, d = layer / 2;
                    positions.push(x-w,y,z-d, x+w,y,z-d, x+w,y,z+d, x-w,y,z+d);
                    indices.push(k,k+1,k+2,k,k+2,k+3);
                    continue;
                }
                if (!prototypes[kind]) {
                    const source = B.MeshBuilder.CreateIcoSphere('buried-' + assets[kind], {
                        radius: 1, subdivisions: 2, flat: true
                    }, scene);
                    source.material = material(kind);
                    source.isVisible = source.isPickable = false;
                    prototypes[kind] = source;
                }
                const stone = prototypes[kind].createInstance(assets[kind]);
                stone.isPickable = true;
                stone.parent = group;
                stone.scaling.set(size * 1.3, size * .74, size * .94);
                stone.position.set(x,y,z);
                stone.rotation.set(size * 2, x + z, size);
                track(stone, ['deposit',Math.floor(x),Math.floor(z),layer,kind].join(':'), assets[kind], false);
            }
            if (indices.length) {
                const water = new B.Mesh('groundwater', scene);
                water.parent = group;
                water.isPickable = false;
                const data = new B.VertexData();
                data.positions = positions;
                data.indices = indices;
                data.normals = [];
                B.VertexData.ComputeNormals(positions, indices, data.normals);
                data.applyToMesh(water);
                water.material = material(0);
            }
        };
    };
})(globalThis);
