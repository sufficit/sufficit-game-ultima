// Streamed decorative blades. Gameplay resource meshes and terrain remain independent.
(function (root) {
    'use strict';
    const size = 8;
    const spacing = size / 2;
    const keyOf = (x, z) => x + ':' + z;

    function materialFor(B, scene, view) {
        const material = new B.StandardMaterial('garden-grass', scene);
        material.backFaceCulling = false;
        material.maxSimultaneousLights = 2;
        material.diffuseColor.set(.86, .93, .82);
        material.emissiveColor.set(.085, .14, .044);
        material.specularColor.set(.09, .12, .08);

        new class extends B.MaterialPluginBase {
            constructor() {
                super(material, "StreamedGrassWeather", 190);
                this.registerForExtraEvents = true;
                this._enable(true);
            }
            isCompatible() { return true; }
            getAttributes(attributes) { attributes.push('grassRoot'); }

            getUniforms(language) {
                const names = ['grassView', 'grassWeather'];
                return {
                    ubo: names.map(name => ({ name, size: 4, type: 'vec4' })),
                    vertex: language === B.ShaderLanguage.WGSL ? '' : names.map(name => 'uniform vec4 ' + name + ';').join('\n')
                };
            }

            hardBindForSubMesh(buffer, _scene, _engine, subMesh) {
                const wind = subMesh.getMesh().metadata.wind;
                buffer.updateFloat4('grassView', view.x, view.z, view.range, view.time);
                buffer.updateFloat4('grassWeather', wind[0], wind[1], view.wetness, 0);
            }

            getCustomCode(type, language) {
                if (type !== 'vertex') return null;
                const wgsl = language === B.ShaderLanguage.WGSL;
                const variable = wgsl ? (name, value) => 'let ' + name + ' = ' + value + ';'
                    : (name, value, kind = 'float') => kind + ' ' + name + ' = ' + value + ';';
                const vec3 = wgsl ? 'vec3f' : 'vec3';
                const uniform = wgsl ? 'uniforms.' : '';
                return {
                    CUSTOM_VERTEX_DEFINITIONS: wgsl ? 'attribute grassRoot: vec3f;' : 'attribute vec3 grassRoot;',
                    CUSTOM_VERTEX_UPDATE_POSITION: [
                        '{',
                        variable('base', wgsl ? 'vertexInputs.grassRoot' : 'grassRoot', 'vec3'),
                        variable('eye', uniform + 'grassView', 'vec4'),
                        variable('weather', uniform + 'grassWeather', 'vec4'),
                        variable('fade', '1.0 - smoothstep(eye.z * 0.64, eye.z, length(base.xz - eye.xy))'),
                        variable('height', 'positionUpdated.y - base.y'),
                        variable('phase', 'eye.w * 4.0 - dot(base.xz, weather.xy) * 0.32 + dot(base.xz, ' +
                            (wgsl ? 'vec2f' : 'vec2') + '(0.7, 1.2))'),
                        variable('tip', 'height * height * (0.22 + 0.10 * sin(phase)) / (1.0 + 0.07 * length(weather.xy))'),
                        'positionUpdated = base + (positionUpdated - base) * fade;',
                        'positionUpdated += ' + vec3 + '(weather.x * tip, -height * weather.z * 0.22, weather.y * tip) * fade;',
                        '}'
                    ].join('\n')
                };
            }
        }();
        return material;
    }

    function makeTile(B, scene, material, samples, tx, tz) {
        const positions = [], normals = [], colors = [], roots = [], indices = [];
        function blade(x, y, z, height, yaw, shade) {
            const offset = positions.length / 3;
            const rightX = Math.cos(yaw), rightZ = Math.sin(yaw);
            const curveX = -rightZ * height * .35, curveZ = rightX * height * .35;
            const width = height * .086;
            // Two segments curve up from a wide root to a narrow pointed blade.
            for (const [h, edge] of [[0, -1], [0, 1], [.55, -.65], [.55, .65], [1, 0]]) {
                positions.push(x + rightX * width * edge + curveX * h * h,
                    y + height * h, z + rightZ * width * edge + curveZ * h * h);
                normals.push(0, 1, 0);
                roots.push(x, y, z);
                const light = shade * (.57 + .43 * h);
                colors.push(.39 * light, .62 * light, .21 * light, 1);
            }
            indices.push(offset, offset + 1, offset + 2, offset + 1, offset + 3, offset + 2, offset + 2, offset + 3, offset + 4);
        }
        for (let i = 0; i < samples.length; i += 6) {
            const [x, y, z, height, yaw, shade] = samples.subarray ? samples.subarray(i, i + 6) : samples.slice(i, i + 6);
            blade(x, y, z, height, yaw, shade);
            blade(x + .08 * Math.sin(yaw), y, z + .08 * Math.cos(yaw), height * .7, yaw + 1.35, shade * .89);
        }
        const mesh = new B.Mesh('grass-tile:' + keyOf(tx, tz), scene);
        const vertices = new B.VertexData();
        Object.assign(vertices, { positions, normals, colors, indices });
        vertices.applyToMesh(mesh);
        mesh.setVerticesData('grassRoot', Float32Array.from(roots), false, 3);
        mesh.material = material;
        mesh.isPickable = false;
        mesh.metadata = { x: (tx + .5) * size, z: (tz + .5) * size, wind: [0, 0] };
        // Expand culling bounds by the maximum horizontal wind deformation.
        const bounds = mesh.getBoundingInfo().boundingBox;
        const margin = new B.Vector3(.8, .2, .8);
        mesh.setBoundingInfo(new B.BoundingInfo(bounds.minimum.subtract(margin), bounds.maximum.add(margin)));
        return mesh;
    }

    root.UltimaGrass = {
        create(B, scene, terrain, worldHalf, capped, syncPalette) {
            const view = { x: 0, z: 0, range: capped ? 20 : 30, time: 0, wetness: 0 };
            const material = materialFor(B, scene, view);
            const tiles = new Map();
            let queue = [], lastKey = '', previous = 0, lastWind = [0, 0];
            return {
                update(eye, rain, time) {
                    view.x = eye.x;
                    view.z = eye.z;
                    const elapsed = Math.min(.1, time - previous);
                    view.time = previous = time;
                    if (rain || view.wetness) {
                        view.wetness = terrain.FoliageWetness(view.wetness, rain, elapsed);
                        material.diffuseColor.set(.86 - .24 * view.wetness, .93 - .25 * view.wetness, .82 - .18 * view.wetness);
                        material.specularPower = 18 + 48 * view.wetness;
                    }
                    const anchorX = Math.floor(eye.x / spacing), anchorZ = Math.floor(eye.z / spacing);
                    const key = keyOf(anchorX, anchorZ);
                    if (key !== lastKey) {
                        lastKey = key;
                        queue = [];
                        const reach = view.range + 8;
                        const x0 = anchorX * spacing, z0 = anchorZ * spacing;
                        for (let z = Math.floor((z0 - reach) / size); z <= Math.floor((z0 + reach) / size); z++)
                        for (let x = Math.floor((x0 - reach) / size); x <= Math.floor((x0 + reach) / size); x++) {
                            const distance = Math.hypot((x + .5) * size - x0, (z + .5) * size - z0);
                            if (distance <= reach && !tiles.has(keyOf(x, z))) queue.push({ x, z, distance });
                        }
                        queue.sort((a, b) => b.distance - a.distance);
                        for (const [tileKey, tile] of tiles) {
                            if (Math.hypot((tile.x + .5) * size - x0, (tile.z + .5) * size - z0) > reach + 6) {
                                tile.mesh?.dispose();
                                tiles.delete(tileKey);
                            }
                        }
                    }
                    for (const { mesh } of tiles.values()) {
                        if (!mesh) continue;
                        const dx = Math.max(0, Math.abs(mesh.metadata.x - eye.x) - size / 2);
                        const dz = Math.max(0, Math.abs(mesh.metadata.z - eye.z) - size / 2);
                        const visible = dx * dx + dz * dz < view.range * view.range;
                        if (visible !== mesh.isEnabled()) mesh.setEnabled(visible);
                    }
                    // Stream at most one small patch per draw, nearest first.
                    const next = queue.pop();
                    if (!next) return;
                    syncPalette();
                    const samples = terrain.BuildGrassTile(next.x, next.z, capped ? 13 : 17, worldHalf);
                    const mesh = samples.length ? makeTile(B, scene, material, samples, next.x, next.z) : null;
                    if (mesh) mesh.metadata.wind = lastWind;
                    tiles.set(keyOf(next.x, next.z), { ...next, mesh });
                },
                sampleWind(seconds, strength, localWind) {
                    lastWind = localWind;
                    const meshes = Array.from(tiles.values(), tile => tile.mesh).filter(mesh => mesh?.isEnabled());
                    if (!meshes.length) return;
                    const points = Float64Array.from(meshes.flatMap(mesh => [mesh.metadata.x, mesh.metadata.z]));
                    const winds = terrain.SampleCanopyWind(points, seconds, strength);
                    for (let i = 0; i < meshes.length; i++) meshes[i].metadata.wind = [winds[i * 2], winds[i * 2 + 1]];
                },
                invalidate(cx, cz, chunkSize) {
                    for (const [key, tile] of tiles) {
                        if (Math.abs((tile.x + .5) * size - cx * chunkSize) > (chunkSize + size) / 2 ||
                            Math.abs((tile.z + .5) * size - cz * chunkSize) > (chunkSize + size) / 2) continue;
                        tile.mesh?.dispose();
                        tiles.delete(key);
                    }
                    lastKey = '';
                }
            };
        }
    };
})(globalThis);
