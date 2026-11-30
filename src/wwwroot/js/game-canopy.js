// Shared by the Babylon main-thread and worker garden. Distances are in metres.
(function () {
    'use strict';
    const nearDistance = 14;
    const distantInterval = 1 / 15;
    const models = new Map([["model-tree.pine-crown", "tree.pine"], ["glb-flora.pine", "flora.pine"], ["glb-flora.fern", "flora.fern"]]);
    const rainPlants = 4;
    const contactsPerPlant = 4;

    function foliageMaterial(material, asset) {
        const name = material?.name?.replace(/-std$/, '');
        return asset === 'tree.pine' || name === (asset === 'flora.pine' ? 'Leaves_Pine' : 'Leaves');
    }

    function prepare(B, terrain, prototype, asset) {
        const rest = Float32Array.from(prototype.getVerticesData(B.VertexBuffer.PositionKind) ?? []);
        if (!rest.length) return;
        const indices = prototype.getIndices();
        const foliage = prototype.subMeshes.filter(part => foliageMaterial(part.getMaterial(), asset));
        const triangles = foliage.flatMap(part => Array.from(indices.slice(part.indexStart, part.indexStart + part.indexCount)));
        if (!triangles.length) return;
        const response = terrain.BuildFoliage(Float64Array.from(rest), Int32Array.from(triangles));
        const contacts = [];
        for (let i = rest.length * 2; i < response.length; i += 3) {
            contacts.push(new B.Vector3(response[i], response[i + 1], response[i + 2]));
        }

        // Instances keep their source and interaction identity. Each distance tier shares
        // one vertex buffer per model, regardless of how many plants occupy it.
        const far = prototype.clone(prototype.name + '-canopy-distant', null, true);
        far.isVisible = false;
        far.isPickable = false;
        prototype.addLODLevel(nearDistance, far);
        prototype.makeGeometryUnique();
        const current = rest.slice();
        prototype.setVerticesData(B.VertexBuffer.PositionKind, current, true);
        const distant = rest.slice();
        far.setVerticesData(B.VertexBuffer.PositionKind, distant, true);

        const wetMaterials = new Map();
        const wetCopy = material => {
            if (!wetMaterials.has(material)) {
                const copy = material.clone(material.name + '-canopy-near');
                const color = copy.albedoColor ?? copy.diffuseColor;
                wetMaterials.set(material, {
                    copy, color, dry: color.clone(), roughness: copy.roughness,
                    power: copy.specularPower
                });
            }
            return wetMaterials.get(material).copy;
        };
        const material = prototype.material;
        let nearMaterial;
        if (material?.subMaterials) {
            nearMaterial = material.clone(material.name + '-canopy-near', false);
            nearMaterial.subMaterials = material.subMaterials.map(part => foliageMaterial(part, asset) ? wetCopy(part) : part);
            prototype.material = nearMaterial;
        } else if (material && foliageMaterial(material, asset)) {
            prototype.material = wetCopy(material);
        }
        prototype.onDisposeObservable.addOnce(() => {
            prototype.removeLODLevel(far);
            far.dispose();
            nearMaterial?.dispose();
            for (const { copy } of wetMaterials.values()) copy.dispose();
        });

        let lastWetness = 0;
        let moved = false, distantWeight = 0;
        const height = prototype.getBoundingInfo().boundingBox.extendSize.y * 2;
        return { prototype, contacts, height, updateDistant(weight) {
            if (weight === distantWeight) return;
            distantWeight = weight;
            for (let i = 0; i < distant.length; i++) distant[i] = rest[i] + weight * response[i];
            far.updateVerticesData(B.VertexBuffer.PositionKind, distant);
        }, update(a, b, wetness) {
            if (a || b || moved) {
                for (let i = 0; i < current.length; i++) current[i] = rest[i] + a * response[i] + b * response[i + rest.length];
                prototype.updateVerticesData(B.VertexBuffer.PositionKind, current);
                moved = Boolean(a || b);
            }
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
        const ids = new Set(['scenery.bush', 'flora.flowers', 'scenery.grass2']);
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
        create(B, scene, terrain) {
            const entries = new Map();
            let windInstances = [];
            let windVectors = [];
            let previous = 0, previousScan = -Infinity, previousDistant = -Infinity, wetness = 0, nearby = [], splashes;
            return {
                register(prototype) {
                    const asset = models.get(prototype.name);
                    if (!asset) return;
                    if (!terrain.BuildFoliage || entries.has(prototype)) return;
                    const entry = prepare(B, terrain, prototype, asset);
                    if (!entry) return;
                    entries.set(prototype, entry);
                    prototype.onDisposeObservable.addOnce(() => entries.delete(prototype));
                },
                sampleWind(seconds, strength) {
                    windInstances = [];
                    const positions = [];
                    for (const { prototype } of entries.values()) for (const instance of prototype.instances) {
                        if (!instance.isEnabled()) continue;
                        windInstances.push(instance);
                        positions.push(instance.position.x, instance.position.z);
                    }
                    windVectors = positions.length
                        ? terrain.SampleCanopyWind(Float64Array.from(positions), seconds, strength)
                        : [];
                },
                update(camera, wind, rain, now) {
                    if (!entries.size || now - previous < 1 / 30) return;
                    const step = Math.min(now - previous, .1);
                    previous = now;
                    // Convert world flow to local pitch and roll without changing yaw or the rooted position.
                    // Exponential damping bridges samples and avoids sharp changes at gust fronts.
                    const response = 1 - Math.exp(-step * 6);
                    for (let i = 0; i < windInstances.length; i++) {
                        const instance = windInstances[i];
                        if (instance.isDisposed() || !instance.isEnabled()) continue;
                        const rotation = instance.rotation;
                        const east = windVectors[i * 2];
                        const north = windVectors[i * 2 + 1];
                        const sin = Math.sin(rotation.y), cos = Math.cos(rotation.y);
                        const speed = Math.hypot(east, north);
                        const compliance = speed > 0 ? .105 * Math.tanh(speed / 8) / speed : 0;
                        const pitch = (east * sin + north * cos) * compliance;
                        const roll = (north * sin - east * cos) * compliance;
                        rotation.x += (pitch - rotation.x) * response;
                        rotation.z += (roll - rotation.z) * response;
                    }
                    if (now - previousScan >= .25) {
                        previousScan = now;
                        const eye = camera.globalPosition;
                        nearby = [];
                        for (const entry of entries.values()) for (const instance of entry.prototype.instances) {
                            if (!instance.isEnabled() || !entry.contacts.length) continue;
                            const distance = B.Vector3.DistanceSquared(eye, instance.getBoundingInfo().boundingSphere.centerWorld);
                            if (distance < nearDistance * nearDistance) nearby.push({ entry, instance, distance });
                        }
                        nearby.sort((a, b) => a.distance - b.distance);
                    }

                    if (rain || wetness) wetness = terrain.FoliageWetness(wetness, rain, step);
                    const breeze = Math.min(1, wind * 7);
                    const sway = breeze * (.11 * Math.sin(2.2 * now) + .035 * Math.sin(3.8 * now));
                    if (now - previousDistant >= distantInterval) {
                        previousDistant = now;
                        // Keep shared leaf flutter subtle so each plant's local lean governs distant motion.
                        for (const entry of entries.values()) entry.updateDistant(sway);
                    }
                    const a = sway + breeze * .13 * Math.sin(5.8 * now)
                        + rain * .19 * Math.sin(10.3 * now) * Math.max(0, Math.sin(4.2 * now)) ** 3;
                    const b = breeze * .24 * Math.cos(4.9 * now)
                        + rain * .16 * Math.sin(13.1 * now) * Math.max(0, Math.cos(5.3 * now)) ** 3;
                    const visible = nearby.filter(item => !item.instance.isDisposed() && item.instance.isEnabled());
                    const active = new Set(visible.map(item => item.entry));
                    for (const entry of entries.values()) entry.update(active.has(entry) ? a : 0, active.has(entry) ? b : 0, wetness);
                    if (rain > .12 && visible.length) splashes ??= createSplashes(B, scene);
                    splashes?.(visible.slice(0, rainPlants), now, rain);
                }
            };
        }
    };
})();
