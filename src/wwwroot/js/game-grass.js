// Streamed decorative blades. Gameplay resource meshes and terrain remain independent.
(function (root) {
    'use strict';
    const keyOf = (x, z) => x + ':' + z;

    function materialFor(B, scene, view, distant, lawn = false) {
        const material = new B.StandardMaterial(distant ? 'garden-grass-distant' : 'garden-grass', scene);
        material.backFaceCulling = false;
        material.maxSimultaneousLights = distant ? 1 : 2;
        material.diffuseColor.set(.86, .93, .82);
        material.emissiveColor.set(.09, .15, .049);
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
            getSamplers(samplers) { if (!distant) samplers.push('lawnPressure'); }

            getUniforms(language) {
                const names = ['grassView', 'grassPatch', 'grassBlend', ...(!distant ? ['grassEast', 'grassNorth'] : [])];
                return {
                    ubo: [...names.map(name => ({ name, size: 4, type: 'vec4' })),
                        ...(!distant ? [root.UltimaGrassContacts.uniform] : [])],
                    vertex: language === B.ShaderLanguage.WGSL ? '' :
                        [...names, ...(!distant ? ['pressureArea'] : [])].map(name => 'uniform vec4 ' + name + ';').join('\n')
                };
            }

            hardBindForSubMesh(buffer, _scene, _engine, subMesh) {
                const tile = subMesh.getMesh().metadata;
                buffer.updateFloat4('grassView', view.x, view.z, view.range, view.far);
                buffer.updateFloat4('grassPatch', tile.minX, tile.minZ, tile.inverseSize, view.wetness);
                const end = view.lawnRange;
                buffer.updateFloat4('grassBlend', end ? end * .72 : -2, end || -1, 0, 0);
                if (!distant) {
                    view.footprints.bind(buffer);
                    const wind = tile.wind;
                    buffer.updateFloat4('grassEast', wind[0], wind[2], wind[4], wind[6]);
                    buffer.updateFloat4('grassNorth', wind[1], wind[3], wind[5], wind[7]);
                }
            }

            getCustomCode(type, language) {
                const wgsl = language === B.ShaderLanguage.WGSL;
                if (type === 'fragment' && lawn) return {
                    CUSTOM_FRAGMENT_UPDATE_DIFFUSE: wgsl
                        ? 'baseColor = vec4f(mix(baseColor.rgb, vec3f(0.34, 0.46, 0.20), 0.76), baseColor.a);'
                        : 'baseColor.rgb = mix(baseColor.rgb, vec3(0.34, 0.46, 0.20), 0.76);'
                };
                if (type !== 'vertex') return null;
                const variable = wgsl ? (name, value) => 'let ' + name + ' = ' + value + ';'
                    : (name, value, kind = 'float') => kind + ' ' + name + ' = ' + value + ';';
                const vec3 = wgsl ? 'vec3f' : 'vec3';
                const vec2 = wgsl ? 'vec2f' : 'vec2';
                const uniform = wgsl ? 'uniforms.' : '';
                return {
                    CUSTOM_VERTEX_DEFINITIONS: [
                        wgsl ? 'attribute grassRoot: vec3f;' : 'attribute vec3 grassRoot;',
                        !distant ? root.UltimaGrassContacts.shader(wgsl) : ''
                    ].join('\n'),
                    CUSTOM_VERTEX_UPDATE_POSITION: [
                        '{',
                        variable('base', wgsl ? 'vertexInputs.grassRoot' : 'grassRoot', 'vec3'),
                        variable('eye', uniform + 'grassView', 'vec4'),
                        variable('tileData', uniform + 'grassPatch', 'vec4'),
                        variable('distanceToEye', 'length(base.xz - eye.xy)'),
                        variable('band', uniform + 'grassBlend', 'vec4'),
                        variable('rangeFade', distant
                            ? 'smoothstep(eye.z * 0.64, eye.z, distanceToEye) * (1.0 - smoothstep(eye.w * 0.76, eye.w, distanceToEye))'
                            : '1.0 - smoothstep(eye.z * 0.64, eye.z, distanceToEye)'),
                        variable('lawnFade', 'smoothstep(band.x, band.y, distanceToEye)'),
                        variable('fade', distant ? 'rangeFade' : lawn ? 'rangeFade * (1.0 - lawnFade)'
                            : 'rangeFade * mix(0.76, 1.0, lawnFade)'),
                        variable('height', 'positionUpdated.y - base.y'),
                        'positionUpdated = base + (positionUpdated - base) * fade;',
                        ...(distant ? ['positionUpdated.y -= height * tileData.w * 0.12 * fade;'] : [
                            variable('cell', 'clamp((base.xz - tileData.xy) * tileData.z, ' + vec2 + '(0.0), ' + vec2 + '(1.0))', 'vec2'),
                            variable('east', uniform + 'grassEast', 'vec4'),
                            variable('north', uniform + 'grassNorth', 'vec4'),
                            variable('flow', vec2 + '(mix(mix(east.x, east.y, cell.x), mix(east.z, east.w, cell.x), cell.y), ' +
                                'mix(mix(north.x, north.y, cell.x), mix(north.z, north.w, cell.x), cell.y))', 'vec2'),
                            variable('flexScale', 'height * height * 0.88 / (1.0 + 0.07 * length(flow))'),
                            variable('compression', 'lawnCompression(base.xz)'),
                            'positionUpdated += ' + vec3 + '(flow.x * flexScale * (1.0 - compression), ' +
                                '-height * max(tileData.w * 0.22, compression * 0.88), flow.y * flexScale * (1.0 - compression)) * fade;'
                        ]),
                        '}'
                    ].join('\n')
                };
            }
        }();
        return material;
    }

    // The engine (TerrainGrassModel) builds the ribbons: [vertices, indices] as uint32, then positions, normals,
    // colours and roots as float32, then uint16 indices.
    function grassGeometry(terrain, samples, tier, groundAt) {
        const bytes = terrain.BuildGrassClumps(Float64Array.from(samples), tier, !!groundAt);
        const aligned = bytes.byteOffset % 4 ? bytes.slice() : bytes;
        const { buffer, byteOffset } = aligned;
        const [vertices, indices] = new Uint32Array(buffer, byteOffset, 2);
        let offset = byteOffset + 8;
        const floats = count => { const view = new Float32Array(buffer, offset, count); offset += count * 4; return view; };
        const positions = floats(vertices * 3), normals = floats(vertices * 3), colors = floats(vertices * 4), roots = floats(vertices * 3);
        return { positions, normals, colors, roots, indices: new Uint16Array(buffer, offset, indices) };
    }

    function makeTile(B, scene, terrain, material, samples, tx, tz, size, distant, quality, source, groundAt) {
        const { roots, ...geometry } = source ? root.UltimaLawn.build(terrain, source, samples) : grassGeometry(terrain, samples, distant ? 'far' : quality, groundAt);
        const mesh = new B.Mesh((source ? 'lawn-tile:' : distant ? 'grass-distant:' : 'grass-tile:') + keyOf(tx, tz), scene);
        const vertices = new B.VertexData();
        Object.assign(vertices, geometry);
        vertices.applyToMesh(mesh);
        mesh.setVerticesData('grassRoot', roots, false, 3);
        mesh.material = material;
        mesh.isPickable = false;
        mesh.receiveShadows = !distant;
        mesh.metadata = { x: (tx + .5) * size, z: (tz + .5) * size, minX: tx * size, minZ: tz * size, inverseSize: 1 / size };
        // Expand culling bounds by the maximum horizontal wind deformation.
        const bounds = mesh.getBoundingInfo().boundingBox;
        const margin = new B.Vector3(.8, .2, .8);
        mesh.setBoundingInfo(new B.BoundingInfo(bounds.minimum.subtract(margin), bounds.maximum.add(margin)));
        return mesh;
    }

    function streamTiles(B, scene, terrain, worldHalf, material, size, subdivisions, range, inner, syncPalette, groundAt, quality, source) {
        const tiles = new Map();
        const distant = !source && inner > 0;
        let queue = [], lastKey = '', exhaustedView = -1;
        const spacing = 4;
        const sphere = Math.hypot(size / 2, size / 2, size * .45);
        return {
            setRange(nextRange, nextInner = 0) {
                if (range === nextRange && inner === nextInner) return;
                range = nextRange;
                inner = nextInner;
                lastKey = '';
            },
            update(eye) {
                const anchorX = Math.floor(eye.x / spacing), anchorZ = Math.floor(eye.z / spacing);
                const key = keyOf(anchorX, anchorZ);
                if (key !== lastKey) {
                    lastKey = key;
                    queue = [];
                    exhaustedView = -1;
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
            buildOne(wind, visibility, background) {
                if (!queue.length) return false;
                let next;
                if (!visibility || distant) next = queue.pop();
                else {
                    // A stationary view has no reason to scan a queue of known background tiles.
                    if (exhaustedView !== visibility.revision) {
                        next = root.UltimaVegetationView.takeTile(queue, tile => {
                            const x = (tile.x + .5) * size, z = (tile.z + .5) * size;
                            tile.y ??= groundAt(x, z);
                            if (visibility.includes(x, tile.y, z, sphere)) return 2;
                            return visibility.near(x, z, size * .71 + 4) ? 1 : 0;
                        });
                        if (!next) exhaustedView = visibility.revision;
                    }
                    if (!next && background) next = queue.pop();
                }
                if (!next) return false;
                syncPalette();
                const samples = terrain.BuildGrassTile(next.x, next.z, subdivisions, worldHalf, size);
                const mesh = samples.length ? makeTile(B, scene, terrain, material, samples, next.x, next.z, size, distant, quality, source, groundAt) : null;
                if (mesh && !distant) {
                    mesh.metadata.wind = Float64Array.from(wind);
                    mesh.metadata.targetWind = Float64Array.from(wind);
                }
                tiles.set(keyOf(next.x, next.z), { ...next, mesh });
                return true;
            },
            meshes() { return Array.from(tiles.values(), tile => tile.mesh).filter(mesh => mesh?.isEnabled()); },
            dispose() {
                for (const tile of tiles.values()) tile.mesh?.dispose();
                tiles.clear();
                queue = [];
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

    const densityKey = 'ultima.grass-density';
    const levels = ['normal', 'dense', 'very-dense'];
    const defaultDensity = 'dense';
    const normalize = value => levels.includes(value) ? value : defaultDensity;
    function readDensity() {
        try { return normalize(root.localStorage?.getItem(densityKey)); }
        catch { return defaultDensity; }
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
        create(B, scene, terrain, worldHalf, quality, syncPalette, groundAt, contact, visibility) {
            const [range, far, divisions, farDivisions, lawnRange, lawnDivisions, compact] = quality;
            const footprints = root.UltimaGrassContacts.create(B, scene, terrain, contact);
            const view = { x: 0, z: 0, range, far, wetness: 0, lawnRange: 0, footprints };
            const material = materialFor(B, scene, view, false);
            const horizon = materialFor(B, scene, view, true);
            const makeNear = count => streamTiles(B, scene, terrain, worldHalf, material, 8, count, view.range, 0, syncPalette, groundAt, compact ? 'compact' : 'full');
            let nearTiles = makeNear(divisions);
            const farTiles = streamTiles(B, scene, terrain, worldHalf, horizon, 24, farDivisions, far, range * .64, syncPalette, groundAt);
            let lawnTiles, lawnMaterial, lawnSource, nearCount = divisions, lawnCount = lawnDivisions, lawnDistance = lawnRange;
            const makeLawn = () => streamTiles(B, scene, terrain, worldHalf, lawnMaterial, 4,
                lawnCount, view.lawnRange, 0, syncPalette, groundAt, null, lawnSource);
            const animatedMeshes = () => [...nearTiles.meshes(), ...(lawnTiles?.meshes() ?? [])];
            let previous = 0, lastWind = new Float64Array(8), frame = 0;
            return {
                footprints,
                setQuality([near, distant, count, , lawnDistanceNext, lawn]) {
                    view.range = near;
                    view.far = distant;
                    farTiles.setRange(distant, near * .64);
                    if (count !== nearCount) {
                        nearCount = count;
                        nearTiles.dispose();
                        nearTiles = makeNear(count);
                    } else nearTiles.setRange(near);
                    lawnDistance = lawnDistanceNext;
                    if (lawnSource) view.lawnRange = lawnDistance;
                    if (lawn !== lawnCount) {
                        lawnCount = lawn;
                        lawnTiles?.dispose();
                        if (lawnSource) lawnTiles = makeLawn();
                    } else lawnTiles?.setRange(lawnDistance);
                },
                registerLawn(source) {
                    lawnSource = source;
                    lawnMaterial = materialFor(B, scene, view, false, true);
                    lawnMaterial.diffuseTexture = source.texture;
                    lawnMaterial.diffuseTexture.hasAlpha = true;
                    lawnMaterial.transparencyMode = B.Material.MATERIAL_ALPHATEST;
                    lawnMaterial.alphaCutOff = source.cutoff;
                    view.lawnRange = lawnDistance;
                    lawnTiles = makeLawn();
                },
                update(eye, rain, time, daylight, player, rigs) {
                    view.x = eye.x;
                    view.z = eye.z;
                    const elapsed = Math.min(.1, time - previous);
                    material.emissiveColor.set(.031 + .103 * daylight, .052 + .16 * daylight, .018 + .047 * daylight);
                    previous = time;
                    if (rain || view.wetness) {
                        view.wetness = terrain.FoliageWetness(view.wetness, rain, elapsed);
                        const w = view.wetness;
                        material.diffuseColor.set(.86 - .24 * w, .93 - .25 * w, .82 - .18 * w);
                        material.specularPower = 18 + 48 * w;
                        horizon.diffuseColor.set(.86 - .16 * w, .93 - .17 * w, .82 - .12 * w);
                    }
                    footprints.update(player, rigs, time, view.wetness);
                    if (lawnMaterial) {
                        lawnMaterial.diffuseColor.copyFrom(material.diffuseColor);
                        lawnMaterial.emissiveColor.copyFrom(material.emissiveColor);
                        lawnMaterial.specularPower = material.specularPower;
                    }
                    nearTiles.update(eye);
                    lawnTiles?.update(eye);
                    farTiles.update(eye);
                    const blend = 1 - Math.exp(-elapsed * 3.5);
                    for (const mesh of animatedMeshes()) {
                        const { wind, targetWind } = mesh.metadata;
                        for (let i = 0; i < wind.length; i++) wind[i] += (targetWind[i] - wind[i]) * blend;
                    }
                    // Alternate uploads after initial near coverage. Never upload more than one tile per draw.
                    ++frame;
                    if (frame % 4 === 1 && lawnTiles?.buildOne(lastWind, visibility, frame % 64 === 1)) return;
                    if (frame > 12 && frame % 3 === 0 && farTiles.buildOne()) return;
                    if (!nearTiles.buildOne(lastWind, visibility, frame % 32 === 0)) farTiles.buildOne();
                },
                sampleWind(seconds, strength, localWind) {
                    for (let i = 0; i < lastWind.length; i++) lastWind[i] = localWind[i % 2];
                    const meshes = animatedMeshes();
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
                    lawnTiles?.invalidate(cx, cz, chunkSize);
                }
            };
        }
    };
})(globalThis);
