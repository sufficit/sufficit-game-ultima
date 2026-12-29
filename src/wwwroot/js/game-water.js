// Painted water shares a normal map. Each brush has an independent UV transform.
(function (root) {
    'use strict';

    root.UltimaWater = {
        create(B, scene, terrain, resourceId, track) {
            let sharedTexture;
            const surfaces = new Map();
            const period = 3; // metres per texture repeat
            function add(op, id) {
                if (!sharedTexture) {
                    sharedTexture = B.RawTexture.CreateRGBATexture(terrain.RasterizeWater(128), 128, 128,
                        scene, true, false, B.Texture.TRILINEAR_SAMPLINGMODE);
                }
                const disc = B.MeshBuilder.CreateDisc('water', { radius: op.r, tessellation: 24 }, scene);
                disc.rotation.x = Math.PI / 2;
                disc.isPickable = false;

                // Use explicit model-space UVs so positive U and V always mean world east and north.
                const positions = disc.getVerticesData(B.VertexBuffer.PositionKind);
                const uv = [];
                for (let i = 0; i < positions.length; i += 3) {
                    uv.push(.5 + positions[i] / (2 * op.r), .5 + positions[i + 1] / (2 * op.r));
                }
                disc.setVerticesData(B.VertexBuffer.UVKind, uv);

                const material = new B.StandardMaterial('waterMat', scene);
                material.diffuseColor.set(.10, .34, .55);
                material.specularColor.set(.7, .7, .7);
                material.emissiveColor.set(.02, .05, .08);
                material.alpha = .74;
                const texture = sharedTexture.clone();
                texture.uScale = texture.vScale = 2 * op.r / period;
                texture.level = .6;
                material.bumpTexture = texture;
                const fresnel = new B.FresnelParameters();
                fresnel.bias = .15;
                fresnel.power = 2.2;
                fresnel.leftColor.set(0, .03, .06);
                fresnel.rightColor.set(.45, .62, .78);
                material.emissiveFresnelParameters = fresnel;
                disc.material = material;
                disc.position.set(op.x, terrain.Height(op.x, op.z) + (op.dh ?? .12), op.z);
                track(disc, id, 'material.water', false, { x: op.x, z: op.z, r: op.r });
                return { disc, texture, current: [0, 0] };
            }

            return {
                sync(paints) {
                    const remaining = new Set(surfaces.keys());
                    for (const op of paints) {
                        if (op.mat !== 'water') continue;
                        const id = resourceId('water', op);
                        remaining.delete(id);
                        let entry = surfaces.get(id);
                        if (!entry) {
                            entry = add(op, id);
                            surfaces.set(id, entry);
                        }
                        entry.disc.position.y = terrain.Height(op.x, op.z) + (op.dh ?? .12);
                        entry.current = terrain.WaterCurrent(op.x, op.z, op.r);
                    }
                    for (const id of remaining) {
                        surfaces.get(id).disc.dispose(false, true);
                        surfaces.delete(id);
                    }
                },
                update(delta) {
                    for (const { disc, texture, current } of surfaces.values()) {
                        if (!disc.isEnabled() || (current[0] === 0 && current[1] === 0)) continue;
                        // Offsets move the sampling window opposite to the visible flow.
                        texture.uOffset = (texture.uOffset - current[0] * delta / period) % 1;
                        texture.vOffset = (texture.vOffset - current[1] * delta / period) % 1;
                    }
                }
            };
        }
    };
})(globalThis);
