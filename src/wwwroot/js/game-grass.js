// Streamed decorative blades. Gameplay resource meshes and terrain remain independent.
(function (root) {
    'use strict';
    const keyOf = (x, z) => x + ':' + z;

    function materialFor(B, scene, view, distant) {
        const material = new B.StandardMaterial(distant ? 'garden-grass-distant' : 'garden-grass', scene);
        material.backFaceCulling = false;
        material.maxSimultaneousLights = distant ? 1 : 2;
        material.diffuseColor.set(.86, .93, .82);
        material.emissiveColor.set(.085, .14, .044);
        if (distant) material.specularColor.set(0, 0, 0);
        else material.specularColor.set(.09, .12, .08);

        new class extends B.MaterialPluginBase {
            constructor() {
                super(material, "StreamedGrassWeather", 190, { GRASS_HORIZON: false });
                this.registerForExtraEvents = true;
                this._enable(true);
            }
            isCompatible() { return true; }
            prepareDefines(defines) { defines.GRASS_HORIZON = distant; }
            getAttributes(attributes) { attributes.push('grassRoot'); }

            getUniforms(language) {
                const names = ['grassView', 'grassPatch', ...(!distant ? ['grassEast', 'grassNorth'] : [])];
                return {
                    ubo: names.map(name => ({ name, size: 4, type: 'vec4' })),
                    vertex: language === B.ShaderLanguage.WGSL ? '' : names.map(name => 'uniform vec4 ' + name + ';').join('\n')
                };
            }

            hardBindForSubMesh(buffer, _scene, _engine, subMesh) {
                const tile = subMesh.getMesh().metadata;
                buffer.updateFloat4('grassView', view.x, view.z, view.range, view.far);
                buffer.updateFloat4('grassPatch', tile.minX, tile.minZ, tile.inverseSize, view.wetness);
                if (!distant) {
                    const wind = tile.wind;
                    buffer.updateFloat4('grassEast', wind[0], wind[2], wind[4], wind[6]);
                    buffer.updateFloat4('grassNorth', wind[1], wind[3], wind[5], wind[7]);
                }
            }

            getCustomCode(type, language) {
                if (type !== 'vertex') return null;
                const wgsl = language === B.ShaderLanguage.WGSL;
                const variable = wgsl ? (name, value) => 'let ' + name + ' = ' + value + ';'
                    : (name, value, kind = 'float') => kind + ' ' + name + ' = ' + value + ';';
                const vec3 = wgsl ? 'vec3f' : 'vec3';
                const vec2 = wgsl ? 'vec2f' : 'vec2';
                const uniform = wgsl ? 'uniforms.' : '';
                return {
                    CUSTOM_VERTEX_DEFINITIONS: wgsl ? 'attribute grassRoot: vec3f;' : 'attribute vec3 grassRoot;',
                    CUSTOM_VERTEX_UPDATE_POSITION: [
                        '{',
                        variable('base', wgsl ? 'vertexInputs.grassRoot' : 'grassRoot', 'vec3'),
                        variable('eye', uniform + 'grassView', 'vec4'),
                        variable('tileData', uniform + 'grassPatch', 'vec4'),
                        variable('distanceToEye', 'length(base.xz - eye.xy)'),
                        variable('fade', distant
                            ? 'smoothstep(eye.z * 0.64, eye.z, distanceToEye) * (1.0 - smoothstep(eye.w * 0.76, eye.w, distanceToEye))'
                            : '1.0 - smoothstep(eye.z * 0.64, eye.z, distanceToEye)'),
                        variable('height', 'positionUpdated.y - base.y'),
                        'positionUpdated = base + (positionUpdated - base) * fade;',
                        ...(distant ? ['positionUpdated.y -= height * tileData.w * 0.12 * fade;'] : [
                            variable('cell', 'clamp((base.xz - tileData.xy) * tileData.z, ' + vec2 + '(0.0), ' + vec2 + '(1.0))', 'vec2'),
                            variable('east', uniform + 'grassEast', 'vec4'),
                            variable('north', uniform + 'grassNorth', 'vec4'),
                            variable('flow', vec2 + '(mix(mix(east.x, east.y, cell.x), mix(east.z, east.w, cell.x), cell.y), ' +
                                'mix(mix(north.x, north.y, cell.x), mix(north.z, north.w, cell.x), cell.y))', 'vec2'),
                            variable('flexScale', 'height * height * 0.28 / (1.0 + 0.07 * length(flow))'),
                            'positionUpdated += ' + vec3 + '(flow.x * flexScale, -height * tileData.w * 0.22, flow.y * flexScale) * fade;'
                        ]),
                        '}'
                    ].join('\n')
                };
            }
        }();
        return material;
    }

    function makeTile(B, scene, material, samples, tx, tz, size, distant) {
        const positions = [], normals = [], colors = [], roots = [], indices = [];
        function blade(x, y, z, height, yaw, shade) {
            const offset = positions.length / 3;
            const rightX = Math.cos(yaw), rightZ = Math.sin(yaw);
            const curveX = -rightZ * height * .35, curveZ = rightX * height * .35;
            const width = height * (distant ? .65 : .086);
            // The horizon uses one triangle instead of two articulated blades per clump.
            for (const [h, edge] of distant ? [[0, -1], [0, 1], [1, 0]] : [[0, -1], [0, 1], [.55, -.65], [.55, .65], [1, 0]]) {
                positions.push(x + rightX * width * edge + curveX * h * h,
                    y + height * h, z + rightZ * width * edge + curveZ * h * h);
                normals.push(0, 1, 0);
                roots.push(x, y, z);
                const light = shade * (.57 + .43 * h);
                colors.push(.39 * light, .62 * light, .21 * light, 1);
            }
            indices.push(offset, offset + 1, offset + 2);
            if (!distant) indices.push(offset + 1, offset + 3, offset + 2, offset + 2, offset + 3, offset + 4);
        }
        for (let i = 0; i < samples.length; i += 6) {
            const [x, y, z, height, yaw, shade] = samples.subarray ? samples.subarray(i, i + 6) : samples.slice(i, i + 6);
            blade(x, y, z, distant ? height * .72 : height, yaw, shade);
            if (!distant) blade(x + .08 * Math.sin(yaw), y, z + .08 * Math.cos(yaw), height * .7, yaw + 1.35, shade * .89);
        }
        const mesh = new B.Mesh((distant ? 'grass-distant:' : 'grass-tile:') + keyOf(tx, tz), scene);
        const vertices = new B.VertexData();
        Object.assign(vertices, { positions, normals, colors, indices });
        vertices.applyToMesh(mesh);
        mesh.setVerticesData('grassRoot', Float32Array.from(roots), false, 3);
        mesh.material = material;
        mesh.isPickable = false;
        mesh.metadata = { x: (tx + .5) * size, z: (tz + .5) * size, minX: tx * size, minZ: tz * size, inverseSize: 1 / size };
        // Expand culling bounds by the maximum horizontal wind deformation.
        const bounds = mesh.getBoundingInfo().boundingBox;
        const margin = new B.Vector3(.8, .2, .8);
        mesh.setBoundingInfo(new B.BoundingInfo(bounds.minimum.subtract(margin), bounds.maximum.add(margin)));
        return mesh;
    }

    function streamTiles(B, scene, terrain, worldHalf, material, size, subdivisions, range, inner, syncPalette) {
        const tiles = new Map();
        const distant = inner > 0;
        let queue = [], lastKey = '';
        const spacing = 4;
        return {
            update(eye) {
                const anchorX = Math.floor(eye.x / spacing), anchorZ = Math.floor(eye.z / spacing);
                const key = keyOf(anchorX, anchorZ);
                if (key !== lastKey) {
                    lastKey = key;
                    queue = [];
                    const reach = range + size;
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
                    const x = Math.abs(mesh.metadata.x - eye.x), z = Math.abs(mesh.metadata.z - eye.z);
                    const visible = Math.hypot(Math.max(0, x - size / 2), Math.max(0, z - size / 2)) < range &&
                        Math.hypot(x + size / 2, z + size / 2) > inner;
                    if (visible !== mesh.isEnabled()) mesh.setEnabled(visible);
                }
            },
            buildOne(wind) {
                const next = queue.pop();
                if (!next) return false;
                syncPalette();
                const samples = terrain.BuildGrassTile(next.x, next.z, subdivisions, worldHalf, size);
                const mesh = samples.length ? makeTile(B, scene, material, samples, next.x, next.z, size, distant) : null;
                if (mesh && !distant) {
                    mesh.metadata.wind = Float64Array.from(wind);
                    mesh.metadata.targetWind = Float64Array.from(wind);
                }
                tiles.set(keyOf(next.x, next.z), { ...next, mesh });
                return true;
            },
            meshes() { return Array.from(tiles.values(), tile => tile.mesh).filter(mesh => mesh?.isEnabled()); },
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

    const densityKey = 'ultima.grass-density';
    const levels = ['normal', 'dense', 'very-dense'];
    const normalize = value => levels.includes(value) ? value : levels[0];
    function readDensity() {
        try { return normalize(root.localStorage?.getItem(densityKey)); }
        catch { return levels[0]; }
    }

    const bootDensity = readDensity();
    root.UltimaGrass = {
        bootDensity,
        readPreferences() { return [readDensity(), bootDensity]; },
        setPreference(value) {
            const density = normalize(value);
            try { root.localStorage?.setItem(densityKey, density); } catch { /* Private storage. */ }
            return density;
        },
        create(B, scene, terrain, worldHalf, capped, syncPalette, species, density) {
            const [range, far] = terrain.VisionDetailRanges(species, capped);
            const view = { x: 0, z: 0, range, far, wetness: 0 };
            const material = materialFor(B, scene, view, false);
            const horizon = materialFor(B, scene, view, true);
            const divisions = (capped ? [13, 15, 17] : [17, 20, 24])[levels.indexOf(normalize(density))];
            const nearTiles = streamTiles(B, scene, terrain, worldHalf, material, 8, divisions, range, 0, syncPalette);
            const farTiles = streamTiles(B, scene, terrain, worldHalf, horizon, 24, capped ? 12 : 15, far, range * .64, syncPalette);
            let previous = 0, lastWind = new Float64Array(8), frame = 0;
            return {
                update(eye, rain, time) {
                    view.x = eye.x;
                    view.z = eye.z;
                    const elapsed = Math.min(.1, time - previous);
                    previous = time;
                    if (rain || view.wetness) {
                        view.wetness = terrain.FoliageWetness(view.wetness, rain, elapsed);
                        const w = view.wetness;
                        material.diffuseColor.set(.86 - .24 * w, .93 - .25 * w, .82 - .18 * w);
                        material.specularPower = 18 + 48 * w;
                        horizon.diffuseColor.set(.86 - .16 * w, .93 - .17 * w, .82 - .12 * w);
                    }
                    nearTiles.update(eye);
                    farTiles.update(eye);
                    const blend = 1 - Math.exp(-elapsed * 3.5);
                    for (const mesh of nearTiles.meshes()) {
                        const { wind, targetWind } = mesh.metadata;
                        for (let i = 0; i < wind.length; i++) wind[i] += (targetWind[i] - wind[i]) * blend;
                    }
                    // Alternate uploads after initial near coverage. Never upload more than one tile per draw.
                    if (++frame > 12 && frame % 3 === 0 && farTiles.buildOne()) return;
                    if (!nearTiles.buildOne(lastWind)) farTiles.buildOne();
                },
                sampleWind(seconds, strength, localWind) {
                    for (let i = 0; i < lastWind.length; i++) lastWind[i] = localWind[i % 2];
                    const meshes = nearTiles.meshes();
                    if (!meshes.length) return;
                    // Neighbouring tiles sample the same world-space corners. The shader
                    // interpolates at each blade root, so the flow crosses tile boundaries.
                    const points = Float64Array.from(meshes.flatMap(({ metadata: tile }) => {
                        const x = tile.minX, z = tile.minZ, size = 1 / tile.inverseSize;
                        return [x, z, x + size, z, x, z + size, x + size, z + size];
                    }));
                    const winds = terrain.SampleCanopyWind(points, seconds, strength);
                    for (let i = 0; i < meshes.length; i++) {
                        const target = meshes[i].metadata.targetWind;
                        for (let j = 0; j < target.length; j++) target[j] = winds[i * target.length + j];
                    }
                },
                invalidate(cx, cz, chunkSize) {
                    nearTiles.invalidate(cx, cz, chunkSize);
                    farTiles.invalidate(cx, cz, chunkSize);
                }
            };
        }
    };
})(globalThis);
