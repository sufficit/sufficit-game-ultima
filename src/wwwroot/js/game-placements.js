(function (scope) {
    'use strict';

    scope.createWorldPlacements = function ({
        getScene, getAvatarPositions, lookupAsset, getShadows, terrainHeight, trackGlbObstacle, trackGatherable
    }) {
        const placements = new Map();
        const pendingPlacements = new Map();

        const gardenLanterns = new Map();
        const lanternGlobes = new WeakSet();
        const lampRange = 7;
        const lightCellSize = 16;
        const groundLampLimit = 6;
        const lightCells = new Map();
        let lightLayoutDirty = false;
        let lightBounds;
        const lanternPrototypes = new Map();
        const tintedPrototypes = new Map();
        let lanternMetal, lanternGlass, unlitGlass;

        function nearbyLantern(position) {
            let uid = null;
            let nearest = 2 ** 2;
            for (const [mesh, settings] of gardenLanterns) {
                if (!mesh.isEnabled() || Math.abs(mesh.position.y - position.y) > 2) continue;
                const distance = (mesh.position.x - position.x) ** 2 + (mesh.position.z - position.z) ** 2;
                if (distance > nearest || (distance === nearest && uid !== null && settings.uid >= uid)) continue;
                uid = settings.uid;
                nearest = distance;
            }
            return uid;
        }

        function placementParameter(p, name, fallback, min, max) {
            const value = p.parameters?.[name];
            return Number.isFinite(value) ? Math.max(min, Math.min(max, value)) : fallback;
        }

        function rgbColor(rgb) {
            return BABYLON.Color3.FromInts((rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255);
        }

        function tintedPrototype(asset, rgb) {
            if (rgb === 0xffffff) return null;
            const key = asset.name + ':' + rgb;
            let variant = tintedPrototypes.get(key);
            if (variant) return variant;
            const materials = [];
            const tint = material => {
                if (!material) return material;
                const copy = material.clone(key + ':' + material.name);
                materials.push(copy);
                if (material.subMaterials) copy.subMaterials = material.subMaterials.map(tint);
                else if (copy.albedoColor) copy.albedoColor = rgbColor(rgb);
                else if (copy.diffuseColor) copy.diffuseColor = rgbColor(rgb);
                return copy;
            };
            const proto = asset.clone(key, null, true);
            proto.material = tint(asset.material);
            proto.isVisible = false;
            proto.isPickable = false;
            variant = { proto, instances: 0, materials, key, cache: tintedPrototypes };
            tintedPrototypes.set(key, variant);
            return variant;
        }

        function gardenLantern(p, { poleHeight, rgb, ...power }) {
            const scene = getScene();
            if (!lanternMetal) {
                lanternMetal = new BABYLON.StandardMaterial('garden-lantern-metal', scene);
                lanternMetal.diffuseColor = new BABYLON.Color3(0.16, 0.13, 0.09);
                lanternGlass = new BABYLON.StandardMaterial('garden-lantern-glass', scene);
                lanternGlass.diffuseColor = new BABYLON.Color3(1, 0.77, 0.36);
                lanternGlass.emissiveColor = new BABYLON.Color3(1, 0.58, 0.17);
                unlitGlass = new BABYLON.StandardMaterial('garden-lantern-unlit-glass', scene);
                unlitGlass.diffuseColor = new BABYLON.Color3(0.30, 0.27, 0.21);
            }
            const key = poleHeight + ':' + rgb;
            let variant = lanternPrototypes.get(key);
            if (!variant) {
                const base = BABYLON.MeshBuilder.CreateCylinder('lantern-base', { height: 0.14, diameter: 0.34, tessellation: 8 }, scene);
                const post = BABYLON.MeshBuilder.CreateCylinder('lantern-post', { height: poleHeight, diameter: 0.10, tessellation: 8 }, scene);
                const glassBox = { width: 0.26, height: 0.32, depth: 0.26 };
                const lit = BABYLON.MeshBuilder.CreateBox('lantern-glass-lit', glassBox, scene);
                const unlit = BABYLON.MeshBuilder.CreateBox('lantern-glass-unlit', glassBox, scene);
                const roof = BABYLON.MeshBuilder.CreateCylinder('lantern-roof', { height: 0.13, diameterTop: 0.10, diameterBottom: 0.42, tessellation: 4 }, scene);
                base.position.y = 0.07;
                post.position.y = 0.07 + poleHeight / 2;
                roof.position.y = poleHeight + 0.39;
                base.material = post.material = roof.material = lanternMetal;
                const glass = rgb === 0xffab4d ? lanternGlass : lanternGlass.clone('garden-glass-' + rgb);
                if (glass !== lanternGlass) glass.diffuseColor = glass.emissiveColor = rgbColor(rgb);
                lit.material = glass;
                unlit.material = unlitGlass;
                const proto = BABYLON.Mesh.MergeMeshes([base, post, roof], true, true);
                // Keep the glass separate so proximity can change its emission without rebuilding the fixture.
                for (const globe of [lit, unlit]) {
                    globe.isVisible = false;
                    globe.isPickable = false;
                }
                proto.name = 'garden-lantern-prototype-' + key;
                proto.isVisible = false;
                proto.isPickable = false;
                variant = { proto, lit, unlit, instances: 0, materials: glass === lanternGlass ? [] : [glass], key, cache: lanternPrototypes };
                lanternPrototypes.set(key, variant);
            }
            const mesh = variant.proto.createInstance('place-' + p.uid);
            mesh.isVisible = true;
            mesh.isPickable = true;
            const globes = [variant.unlit, variant.lit].map((prototype, index) => {
                const globe = prototype.createInstance('place-glass-' + p.uid + '-' + index);
                globe.parent = mesh;
                lanternGlobes.add(globe);
                globe.position.y = poleHeight + 0.17;
                globe.isPickable = false;
                globe.isVisible = false;
                return globe;
            });
            const settings = { uid: p.uid, poleHeight, rgb, ...power, globes, light: null, active: null };
            gardenLanterns.set(mesh, settings);
            lightLayoutDirty = true;
            mesh.onDisposeObservable.addOnce(() => {
                settings.light?.dispose();
                gardenLanterns.delete(mesh);
                lightLayoutDirty = true;
            });
            return { mesh, variant };
        }

        function sceneLightIntensity({ lumens, lightIntensity }) {
            if (lumens === null) return lightIntensity;
            // Keep the original garden exposure at the nominal lamp output and
            // preserve perceptible steps at higher outputs without clipping.
            const nominalIntensity = 1.05;
            const nominalLumens = nominalIntensity * 4 * Math.PI;
            if (lumens <= nominalLumens) return lumens * nominalIntensity / nominalLumens;
            const fraction = Math.log(lumens / nominalLumens) / Math.log(5000 / nominalLumens);
            return nominalIntensity + (3 - nominalIntensity) * fraction;
        }

        function forLightCells(minX, minZ, maxX, maxZ, visit) {
            for (let x = Math.floor(minX / lightCellSize); x <= Math.floor(maxX / lightCellSize); x++) {
                for (let z = Math.floor(minZ / lightCellSize); z <= Math.floor(maxZ / lightCellSize); z++) {
                    visit(x + ',' + z);
                }
            }
        }

        function updateLanternActivation() {
            let avatars;
            for (const [mesh, settings] of gardenLanterns) {
                const radius = settings.activationDistance;
                // The sensor uses avatar positions on the horizontal plane, independently of light range.
                const active = settings.lightEnabled === 1 && sceneLightIntensity(settings) > 0 &&
                    (radius === 0 || (avatars ??= getAvatarPositions()).some(avatar =>
                        (avatar.x - mesh.position.x) ** 2 + (avatar.z - mesh.position.z) ** 2 <= radius ** 2));
                if (active === settings.active) continue;
                settings.active = active;
                settings.globes[0].isVisible = !active;
                settings.globes[1].isVisible = active;
            }
        }

        function rebuildLightCells() {
            lightLayoutDirty = false;
            lightCells.clear();
            lightBounds = { minX: Infinity, minZ: Infinity, maxX: -Infinity, maxZ: -Infinity };
            for (const [mesh, settings] of gardenLanterns) {
                settings.receivers = [];
                settings.position = null;
                const { x, y, z } = mesh.position;
                settings.position = { x, y: y + (settings.poleHeight + 0.17) * mesh.scaling.y, z };
                lightBounds.minX = Math.min(lightBounds.minX, x - lampRange);
                lightBounds.minZ = Math.min(lightBounds.minZ, z - lampRange);
                lightBounds.maxX = Math.max(lightBounds.maxX, x + lampRange);
                lightBounds.maxZ = Math.max(lightBounds.maxZ, z + lampRange);
                forLightCells(x - lampRange, z - lampRange, x + lampRange, z + lampRange, key => {
                    let cell = lightCells.get(key);
                    if (!cell) lightCells.set(key, cell = []);
                    cell.push(settings);
                });
            }
        }

        function assignLampReceivers(mesh) {
            // Both globe variants keep their light bindings even when hidden.
            if ((mesh.isVisible === false && !lanternGlobes.has(mesh)) || mesh.infiniteDistance || mesh.material?.disableLighting ||
                mesh.isEnabled?.() === false || !mesh.getBoundingInfo) return;
            const { minimumWorld: min, maximumWorld: max } = mesh.getBoundingInfo().boundingBox;
            const minX = Math.max(min.x, lightBounds.minX), minZ = Math.max(min.z, lightBounds.minZ);
            const maxX = Math.min(max.x, lightBounds.maxX), maxZ = Math.min(max.z, lightBounds.maxZ);
            if (!(minX <= maxX && minZ <= maxZ)) return;
            const lamps = new Set();
            forLightCells(minX, minZ, maxX, maxZ, key => {
                for (const lamp of lightCells.get(key) || []) lamps.add(lamp);
            });
            if (!lamps.size) return;
            const centerX = (min.x + max.x) / 2, centerZ = (min.z + max.z) / 2;
            const candidates = [];
            for (const lamp of lamps) {
                const { x, z } = lamp.position;
                const dx = Math.max(min.x - x, 0, x - max.x);
                const dz = Math.max(min.z - z, 0, z - max.z);
                if (dx * dx + dz * dz >= lampRange * lampRange) continue;
                candidates.push({ lamp, distance: (x - centerX) ** 2 + (z - centerZ) ** 2 });
            }
            if (!candidates.length) return;

            // The terrain spans several lamp footprints. Other meshes keep two
            // local lights plus the sun and sky within the default shader budget.
            const ground = mesh.name.startsWith('ground-');
            const limit = ground ? groundLampLimit : 2;
            if (ground && mesh.material && mesh.material.maxSimultaneousLights < groundLampLimit + 2)
                mesh.material.maxSimultaneousLights = groundLampLimit + 2;
            candidates.sort((a, b) => a.distance - b.distance);
            for (const { lamp } of candidates.slice(0, limit)) lamp.receivers.push(mesh);
        }

        function updateGardenLights() {
            const scene = getScene();
            if (!scene || !gardenLanterns.size) return;
            updateLanternActivation();
            if (lightLayoutDirty) rebuildLightCells();
            for (const settings of gardenLanterns.values()) settings.receivers.length = 0;
            if (lightCells.size)
                for (const mesh of scene.meshes) assignLampReceivers(mesh);
            for (const settings of gardenLanterns.values()) {
                const { position, receivers } = settings;
                let light = settings.light;
                if (!receivers.length) {
                    if (light?.isEnabled()) light.setEnabled(false);
                    continue;
                }
                if (!light) {
                    light = new BABYLON.PointLight('garden-light-' + settings.uid, BABYLON.Vector3.Zero(), scene);
                    light.range = lampRange;
                    light.diffuse = rgbColor(settings.rgb);
                    light.position.set(position.x, position.y, position.z);
                    settings.light = light;
                }
                const assigned = light.includedOnlyMeshes || [];
                if (assigned.length !== receivers.length || assigned.some((mesh, i) => mesh !== receivers[i]))
                    light.includedOnlyMeshes = receivers.slice();
                // Keep the point-light inputs fixed so switching changes uniforms, not shader variants.
                const intensity = settings.active ? sceneLightIntensity(settings) : 0;
                if (light.intensity !== intensity) light.intensity = intensity;
                if (!light.isEnabled()) light.setEnabled(true);
            }
        }

        function spawnPlacement(p) {
            if (!p || !p.uid) { return; }
            const lamp = p.asset === 'prop.lantern';
            const asset = lookupAsset(p.asset);
            if (!lamp && !asset) {
                pendingPlacements.set(p.uid, p);
                return;
            }

            const scale = p.scale || 1;
            const sx = placementParameter(p, 'scaleX', scale, 0.05, 8);
            const height = placementParameter(p, 'heightM', null, 0.1, 56);
            let sy = placementParameter(p, 'scaleY', scale, 0.05, 8);
            if (height !== null && asset) {
                const bounds = asset.proto.getBoundingInfo().boundingBox;
                const baseHeight = bounds.maximum.y - bounds.minimum.y;
                if (baseHeight > 0) sy = height / baseHeight;
            }
            const tint = placementParameter(p, 'tintRgb', 0xffffff, 0, 0xffffff);
            const sz = placementParameter(p, 'scaleZ', scale, 0.05, 8);
            const yaw = placementParameter(p, 'rotationY', p.rot || 0, -2 * Math.PI, 2 * Math.PI);
            const lampSettings = lamp ? {
                poleHeight: placementParameter(p, 'poleHeight', 1.4, 0.5, 5),
                rgb: placementParameter(p, 'lightRgb', 0xffab4d, 0, 0xffffff),
                lightIntensity: placementParameter(p, 'lightIntensity', 1.05, 0, 3),
                lumens: placementParameter(p, 'lightLumens', null, 0, 5000),
                activationDistance: placementParameter(p, 'activationDistance', 0, 0, 40),
                lightEnabled: placementParameter(p, 'lightEnabled', 1, 0, 1)
            } : null;
            const existing = placements.get(p.uid);
            const sameAnchor = existing && existing.data.x === p.x && existing.data.y === p.y && existing.data.z === p.z;
            const y = sameAnchor ? existing.mesh.position.y : (p.y || terrainHeight(p.x, p.z)) - 0.02;
            if (existing) {
                const mesh = existing.mesh;
                const previous = gardenLanterns.get(mesh);
                if (existing.data.asset === p.asset && existing.tint === tint &&
                    (!lamp || (previous?.poleHeight === lampSettings.poleHeight && previous.rgb === lampSettings.rgb)) &&
                    sameAnchor && mesh.rotation.y === yaw && mesh.scaling.x === sx && mesh.scaling.y === sy && mesh.scaling.z === sz) {
                    if (previous) Object.assign(previous, lampSettings);
                    existing.data = p;
                    return;
                }
                removePlacement(p.uid);
            }
            const lantern = lamp ? gardenLantern(p, lampSettings) : null;
            const variant = lantern?.variant ?? tintedPrototype(asset.proto, tint);
            const proto = variant?.proto ?? asset.proto;
            const inst = lantern?.mesh ?? proto.createInstance('place-' + p.uid);
            if (variant) variant.instances++;
            inst.position.set(p.x, y, p.z);
            inst.rotation.y = yaw;
            inst.scaling.set(sx, sy, sz);
            try { getShadows()?.addShadowCaster(inst); } catch { /* The shadow generator may have been disposed. */ }
            trackGlbObstacle(inst, proto, p.asset, true);
            trackGatherable(inst, 'placed:' + p.uid, p.asset, false);
            placements.set(p.uid, { mesh: inst, data: p, tint, variant });
        }

        function flushPendingPlacements() {
            const pending = Array.from(pendingPlacements.values());
            pendingPlacements.clear();
            for (const p of pending) { spawnPlacement(p); }
        }

        function removePlacement(uid) {
            const placement = placements.get(uid);
            if (placement) {
                const { mesh, variant } = placement;
                try { getShadows()?.removeShadowCaster(mesh); } catch { /* The shadow generator may have been disposed. */ }
                mesh.dispose();
                placements.delete(uid);
                if (variant && --variant.instances === 0) {
                    variant.cache.delete(variant.key);
                    variant.proto.dispose();
                    variant.lit?.dispose();
                    variant.unlit?.dispose();
                    for (const material of variant.materials) material.dispose();
                }
            }
            pendingPlacements.delete(uid);
        }

        function setPlacements(list) {
            const seen = new Set();
            for (const p of list || []) { if (p && p.uid) { seen.add(p.uid); spawnPlacement(p); } }
            for (const uid of placements.keys()) { if (!seen.has(uid)) { removePlacement(uid); } }
            for (const uid of pendingPlacements.keys()) { if (!seen.has(uid)) { pendingPlacements.delete(uid); } }
        }

        function applyPlacementOp(op) {
            if (op.kind === 'place') { spawnPlacement(op); return true; }
            if (op.kind === 'remove') { removePlacement(op.uid); return true; }
            if (op.kind !== 'customize') return false;
            const placement = placements.get(op.uid)?.data ?? pendingPlacements.get(op.uid);
            if (!placement) return false;
            spawnPlacement({ ...placement, parameters: op.parameters });
            return true;
        }

        return { applyPlacementOp, setPlacements, updateGardenLights, flushPendingPlacements, nearbyLantern };
    };
})(globalThis);
