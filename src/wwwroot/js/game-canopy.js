// Shared by the Babylon main-thread and worker garden. Distances are in metres.
(function () {
    'use strict';
    const nearDistance = 14;
    const models = new Map([["model-tree.pine-crown", "tree.pine"], ["glb-flora.pine", "flora.pine"], ["glb-flora.fern", "flora.fern"]]);
    models.set('glb-scenery.bush', 'scenery.bush');
    const rainPlants = 4;
    const contactsPerPlant = 4;

    function foliageMaterial(material, asset) {
        const name = material?.name?.replace(/-std$/, '');
        return asset === 'tree.pine' || name === (asset === 'scenery.bush' ? 'bilberry_lod1'
            : asset === 'flora.pine' ? 'Leaves_Pine' : 'Leaves');
    }

    function prepareShrub(B, prototype, detailed) {
        const material = prototype.material;
        material.backFaceCulling = false;
        material.twoSidedLighting = true;
        if (material.albedoTexture) {
            material.emissiveTexture = material.albedoTexture;
            material.emissiveColor.set(.14, .14, .14);
        } else if (material.diffuseTexture) {
            material.diffuseTexture.hasAlpha = true;
            material.useAlphaFromDiffuseTexture = true;
            material.transparencyMode = B.Material.MATERIAL_ALPHATEST;
            material.emissiveColor.set(.045, .07, .034);
        }
        globalThis.UltimaShrubMaterial.apply(B, material, detailed);
    }

    // One scalar per vertex gives the free edge more travel. Two coordinates
    // per instance send that flex downstream in the mesh's local axes.
    function windMaterial(B, material, shrub) {
        return new class extends B.MaterialPluginBase {
            constructor() {
                super(material, 'GardenFoliageWind', 190, {}, true, true);
            }

            isCompatible() { return true; }

            getAttributes(attributes) {
                attributes.push('gardenWindFlex', 'gardenWindBend');
                if (shrub) attributes.push('gardenShrubContact', 'gardenShrubAnchor');
            }

            getCustomCode(shaderType, language) {
                if (shaderType !== 'vertex') return null;
                const wgsl = language === B.ShaderLanguage.WGSL;
                const instanced = code => '#ifdef INSTANCES\n' + code + '\n#endif';
                return {
                    CUSTOM_VERTEX_DEFINITIONS: instanced((wgsl
                        ? 'attribute gardenWindFlex: f32;\nattribute gardenWindBend: vec4f;'
                        : 'attribute float gardenWindFlex;\nattribute vec4 gardenWindBend;') +
                        (shrub ? (wgsl ? '\nattribute gardenShrubContact: vec4f;\nattribute gardenShrubAnchor: vec3f;'
                            : '\nattribute vec4 gardenShrubContact;\nattribute vec3 gardenShrubAnchor;') : '')),
                    CUSTOM_VERTEX_UPDATE_POSITION: (shrub ? instanced(globalThis.UltimaShrubContact.deform(wgsl)) + '\n' : '') + instanced(wgsl
                        ? `
                            let flow = vertexInputs.gardenWindBend.xy;
                            let speed = length(flow);
                            let phase = vertexInputs.gardenWindBend.z - dot(positionUpdated.xz, flow / max(speed, 0.001)) * 4.0 + positionUpdated.y * 2.0;
                            let flutter = sin(phase) * vertexInputs.gardenWindBend.w;
                            let flex = vertexInputs.gardenWindFlex;
                            positionUpdated += vec3f(flow.x * (0.72 + 0.28 * flutter), speed * 0.30 * flutter, flow.y * (0.72 + 0.28 * flutter)) * flex;
                        `
                        : `
                            vec2 flow = gardenWindBend.xy;
                            float speed = length(flow);
                            float phase = gardenWindBend.z - dot(positionUpdated.xz, flow / max(speed, 0.001)) * 4.0 + positionUpdated.y * 2.0;
                            float flutter = sin(phase) * gardenWindBend.w;
                            float flex = gardenWindFlex;
                            positionUpdated += vec3(flow.x * (0.72 + 0.28 * flutter), speed * 0.30 * flutter, flow.y * (0.72 + 0.28 * flutter)) * flex;
                        `)
                };
            }
        }();
    }

    function prepare(B, terrain, prototype, asset) {
        const rest = Float32Array.from(prototype.getVerticesData(B.VertexBuffer.PositionKind) ?? []);
        if (!rest.length) return;
        const indices = prototype.getIndices();
        const foliage = prototype.subMeshes.filter(part => foliageMaterial(part.getMaterial(), asset));
        const triangles = foliage.flatMap(part => Array.from(indices.slice(part.indexStart, part.indexStart + part.indexCount)));
        if (!triangles.length) return;
        const vertexCount = rest.length / 3;
        const response = terrain.BuildFoliage(Float64Array.from(rest), Int32Array.from(triangles), asset === 'tree.pine');
        const contacts = [];
        for (let i = vertexCount; i < response.length; i += 3) {
            contacts.push(new B.Vector3(response[i], response[i + 1], response[i + 2]));
        }

        // The geometry is shared at every distance. Only the small instanced buffer
        // changes at runtime, with no position-buffer upload per tree or model.
        prototype.setVerticesData('gardenWindFlex', Float32Array.from(response.slice(0, vertexCount)), false, 1);
        prototype.registerInstancedBuffer('gardenWindBend', 4);
        prototype.instancedBuffers.gardenWindBend = new B.Vector4(0, 0, 0, 0);
        const shrub = asset === 'scenery.bush';
        const contact = globalThis.UltimaShrubContact;
        if (shrub) {
            const uv = prototype.getVerticesData(B.VertexBuffer.UVKind);
            prototype.setVerticesData('gardenShrubAnchor', contact.leafAnchors(terrain, rest, uv, indices), false, 3);
        }
        const updateContact = shrub ? contact.create(B, prototype, terrain) : null;

        const wetMaterials = new Map();
        const wetCopy = material => {
            if (!wetMaterials.has(material)) {
                // The procedural crown owns its material. Keep its generated
                // textures attached because Babylon cannot reload them by URL.
                const copy = asset === 'tree.pine' || asset === 'scenery.bush' ? material : material.clone(material.name + '-wind');
                windMaterial(B, copy, shrub);
                const color = copy.albedoColor ?? copy.diffuseColor;
                wetMaterials.set(material, {
                    copy, color, dry: color.clone(), roughness: copy.roughness,
                    power: copy.specularPower
                });
            }
            return wetMaterials.get(material).copy;
        };
        const material = prototype.material;
        let windMultiMaterial;
        if (material?.subMaterials) {
            windMultiMaterial = material.clone(material.name + '-wind', false);
            windMultiMaterial.subMaterials = material.subMaterials.map(part => foliageMaterial(part, asset) ? wetCopy(part) : part);
            prototype.material = windMultiMaterial;
        } else if (material && foliageMaterial(material, asset)) {
            prototype.material = wetCopy(material);
        }
        prototype.onDisposeObservable.addOnce(() => {
            windMultiMaterial?.dispose();
            for (const [original, { copy }] of wetMaterials) if (copy !== original) copy.dispose();
        });

        let lastWetness = 0;
        const height = prototype.getBoundingInfo().boundingBox.extendSize.y * 2;
        return { prototype, contacts, height, updateContact, updateWetness(wetness) {
            if (wetness === lastWetness) return;
            lastWetness = wetness;
            for (const { copy, color, dry, roughness, power } of wetMaterials.values()) {
                dry.scaleToRef(1 - .32 * wetness, color);
                if (Number.isFinite(roughness)) copy.roughness = roughness + (.18 - roughness) * wetness;
                if (Number.isFinite(power)) copy.specularPower = power + (60 - power) * wetness;
            }
        }};
    }

    function createSplashes(B, scene) {
        const lines = Array.from({ length: rainPlants * contactsPerPlant * 2 }, () => [new B.Vector3(), new B.Vector3()]);
        const mesh = B.MeshBuilder.CreateLineSystem('garden-rain-contacts', { lines, updatable: true }, scene);
        mesh.alwaysSelectAsActiveMesh = true;
        mesh.isPickable = false;
        mesh.color = new B.Color3(.68, .86, 1);
        mesh.alpha = .68;
        const point = new B.Vector3();
        return (plants, time, rain) => {
            mesh.setEnabled(rain > .12 && plants.length > 0);
            if (!mesh.isEnabled()) return;
            for (let i = 0; i < lines.length; i++) {
                const plant = plants[Math.floor(i / (contactsPerPlant * 2))];
                const [start, end] = lines[i];
                const phase = (time * 1.23 + Math.floor(i / 2) * .618034) % 1;
                if (!plant || phase > .12 + rain * .11) {
                    start.setAll(0);
                    end.setAll(0);
                    continue;
                }
                const { entry, instance } = plant;
                const contact = entry.contacts[(Math.floor(i / 2) * 11 + Math.floor(time * 1.23)) % entry.contacts.length];
                B.Vector3.TransformCoordinatesToRef(contact, instance.getWorldMatrix(), point);
                const size = Math.max(.035, entry.height * instance.scaling.y * (.014 + phase * .065));
                start.copyFrom(point);
                end.set(point.x + (i % 2 ? -size : size), point.y + size * .8, point.z + size * .45);
            }
            B.MeshBuilder.CreateLineSystem(null, { lines, instance: mesh });
        };
    }

    // Keep the existing cheap whole-plant motion for grass and other garden vegetation.
    function createLegacyWind(grassPrototypes, glbRegistry) {
        const ids = new Set(['flora.flowers']);
        const instances = [];
        let cursor = 0, frames = 0;
        function update(player, wind, time, bearing) {
            if (++frames % 180 === 1) {
                instances.length = 0;
                cursor = 0;
                for (const proto of grassPrototypes()) instances.push(...proto.instances);
                for (const [id, entry] of glbRegistry()) {
                    if (ids.has(id)) instances.push(...entry.proto.instances);
                }
                update.count = instances.length;
            }
            const gust = wind * (.65 + .35 * Math.sin(time * .62));
            const third = Math.ceil(instances.length / 3);
            for (let i = 0; i < third; i++) {
                const instance = instances[cursor];
                cursor = (cursor + 1) % instances.length;
                if (instance.isDisposed() || !instance.isEnabled()) continue;
                const { x, z } = instance.position;
                if (player && (Math.abs(x - player.position.x) > 42 || Math.abs(z - player.position.z) > 42)) continue;
                const angle = bearing - instance.rotation.y;
                const lean = gust * (.5 + .5 * Math.sin(time * 2.1 - x * .57 - z * .24));
                instance.rotation.z = -Math.sin(angle) * lean;
                instance.rotation.x = Math.cos(angle) * lean;
            }
        }
        return Object.assign(update, { count: 0 });
    }

    globalThis.UltimaCanopy = {
        createLegacyWind,
        prepareShrub,
        create(B, scene, terrain, detailRange = 32, visibility) {
            const entries = new Map();
            const windStates = new WeakMap();
            const windInstances = [], visibleWind = [];
            let visibleRevision = -1;
            let nextBackgroundSample = 0, nextBackgroundUpdate = 0;
            function inView(instance, state) {
                if (!visibility) return true;
                if (state.viewRevision !== visibility.revision) {
                    const { centerWorld, radiusWorld } = instance.getBoundingInfo().boundingSphere;
                    state.visible = visibility.includes(centerWorld.x, centerWorld.y, centerWorld.z, radiusWorld);
                    state.viewRevision = visibility.revision;
                }
                return state.visible;
            }
            let previous = 0, previousScan = -Infinity, wetness = 0, nearby = [], splashes;
            return {
                setDetailRange(value) { detailRange = value; },
                register(prototype) {
                    const asset = models.get(prototype.name);
                    if (!asset) return;
                    if (!terrain.BuildFoliage || entries.has(prototype)) return;
                    const entry = prepare(B, terrain, prototype, asset);
                    if (!entry) return;
                    entries.set(prototype, entry);
                    prototype.onDisposeObservable.addOnce(() => entries.delete(prototype));
                },
                sampleWind(seconds, strength, now = seconds) {
                    windInstances.length = 0;
                    visibleRevision = -1;
                    const positions = [], samples = [];
                    const background = now >= nextBackgroundSample;
                    if (background) nextBackgroundSample = now + .8;
                    for (const { prototype } of entries.values()) for (const instance of prototype.instances) {
                        if (!instance.isEnabled()) continue;
                        let state = windStates.get(instance);
                        const fresh = !state;
                        if (fresh) {
                            // The instance owns its bend instead of mutating the prototype buffer.
                            const bend = new B.Vector4(0, 0, 0, 0);
                            state = { instance, east: 0, north: 0, bend, updatedAt: 0, visible: true, viewRevision: -1 };
                            windStates.set(instance, state);
                            instance.instancedBuffers.gardenWindBend = bend;
                        }
                        windInstances.push(state);
                        if (!fresh && !background && !inView(instance, state)) continue;
                        if (background) state.viewRevision = -1;
                        samples.push(state);
                        positions.push(instance.position.x, instance.position.z);
                    }
                    if (!samples.length) return;
                    const vectors = terrain.SampleCanopyWind(Float64Array.from(positions), seconds, strength);
                    for (let i = 0; i < samples.length; i++) {
                        samples[i].east = vectors[i * 2];
                        samples[i].north = vectors[i * 2 + 1];
                    }
                },
                update(camera, rain, now, actors) {
                    if (!entries.size || now - previous < 1 / 30) return;
                    const step = Math.min(now - previous, .1);
                    previous = now;
                    // Damp local flow for the flexible vertices while trunk and root transforms stay fixed.
                    const background = now >= nextBackgroundUpdate;
                    if (background) nextBackgroundUpdate = now + .25;
                    const eye = camera.globalPosition;
                    if (!background && visibility && visibleRevision !== visibility.revision) {
                        visibleWind.length = 0;
                        for (const state of windInstances) {
                            if (!state.instance.isDisposed() && inView(state.instance, state)) visibleWind.push(state);
                        }
                        visibleRevision = visibility.revision;
                    }
                    const budget = background || !visibility ? windInstances : visibleWind;
                    for (const state of budget) {
                        const { instance, bend, east, north } = state;
                        if (instance.isDisposed() || !instance.isEnabled()) continue;
                        const elapsed = state.updatedAt ? Math.min(.30, now - state.updatedAt) : step;
                        state.updatedAt = now;
                        const response = 1 - Math.exp(-elapsed * 9);
                        const rotation = instance.rotation;
                        const sin = Math.sin(rotation.y), cos = Math.cos(rotation.y);
                        const speed = Math.hypot(east, north);
                        const drag = speed > 0 ? Math.tanh(speed / 5) / speed : 0;
                        const localX = (east * cos - north * sin) * drag;
                        const localZ = (east * sin + north * cos) * drag;
                        bend.x += (localX - bend.x) * response;
                        bend.y += (localZ - bend.y) * response;
                        // Retain the overall bend at distance while the fine flutter fades.
                        const distance = Math.hypot(instance.position.x - eye.x, instance.position.z - eye.z);
                        const t = Math.min(1, Math.max(0, (detailRange - distance) / (detailRange * .35)));
                        bend.w = t * t * (3 - 2 * t);
                        if (bend.w) bend.z = (bend.z + elapsed * (3 + Math.hypot(bend.x, bend.y) * 8)) % (2 * Math.PI);
                    }
                    if (now - previousScan >= .25) {
                        previousScan = now;
                        nearby = [];
                        for (const entry of entries.values()) for (const instance of entry.prototype.instances) {
                            if (!instance.isEnabled() || !entry.contacts.length) continue;
                            const distance = B.Vector3.DistanceSquared(eye, instance.getBoundingInfo().boundingSphere.centerWorld);
                            if (distance < (nearDistance * detailRange / 32) ** 2) nearby.push({ entry, instance, distance });
                        }
                        nearby.sort((a, b) => a.distance - b.distance);
                    }

                    if (rain || wetness) wetness = terrain.FoliageWetness(wetness, rain, step);
                    const visible = nearby.filter(item => !item.instance.isDisposed() && item.instance.isEnabled());
                    for (const entry of entries.values()) {
                        entry.updateWetness(wetness);
                        entry.updateContact?.(actors, step);
                    }
                    if (rain > .12 && visible.length) splashes ??= createSplashes(B, scene);
                    splashes?.(visible.slice(0, rainPlants), now, rain);
                }
            };
        }
    };
})();
