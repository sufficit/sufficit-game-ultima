(function (scope) {
    'use strict';

    scope.createWorldPlacements = function ({
        getScene, getAvatarPositions, lookupAsset, getShadows, terrainHeight, trackGlbObstacle, trackGatherable, getEngine
    }) {
        const placements = new Map();
        const pendingPlacements = new Map();

        const gardenLanterns = new Map();
        const lanternGlobes = new WeakSet();
        // The engine (WorldLampReceivers) lays the lamps out and picks the meshes each one lights (7 m range; six
        // lamps for terrain chunks, two for other meshes). Babylon.js needs the range and the ground light budget.
        const lampRange = 7, groundLampLimit = 6;
        let lightLayoutDirty = false;
        let lampOrder = [];
        const lanternPrototypes = new Map();
        const tintedPrototypes = new Map();
        let lanternMetal, lanternGlass, unlitGlass;

        // The engine (WorldLanterns) picks the lantern in reach; equal distances go to the lowest uid.
        function nearbyLantern(position) {
            const lanterns = [...gardenLanterns].filter(([mesh]) => mesh.isEnabled())
                .sort(([, a], [, b]) => (a.uid < b.uid ? -1 : a.uid > b.uid ? 1 : 0));
            if (!lanterns.length) return null;
            const values = lanterns.flatMap(([mesh], order) => [mesh.position.x, mesh.position.y, mesh.position.z, order]);
            const index = getEngine().NearestLantern(position.x, position.y, position.z, values);
            return index >= 0 ? lanterns[index][1].uid : null;
        }

        // The engine (WorldLanterns) clamps lantern parameters to the ranges the server's model declares.
        function lanternSettings(parameters) {
            const read = name => (Number.isFinite(parameters?.[name]) ? parameters[name] : NaN);
            const [poleHeight, rgb, lightIntensity, lumens, activationDistance, lightEnabled] = getEngine().LanternSettings(
                read('poleHeight'), read('lightRgb'), read('lightIntensity'), read('lightLumens'),
                read('activationDistance'), read('lightEnabled'));
            return { poleHeight, rgb, lightIntensity, lumens: Number.isNaN(lumens) ? null : lumens, activationDistance, lightEnabled };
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
            return getEngine().LanternIntensity(lumens ?? NaN, lightIntensity);
        }

        function updateLanternActivation() {
            let avatars;
            for (const [mesh, settings] of gardenLanterns) {
                const radius = settings.activationDistance;
                // The engine (WorldLanterns) decides; the sensor uses avatar positions on the horizontal plane.
                avatars ??= getAvatarPositions().flatMap(avatar => [avatar.x, avatar.z]);
                const active = getEngine().LanternActive(settings.lightEnabled, settings.lumens ?? NaN, settings.lightIntensity,
                    radius, mesh.position.x, mesh.position.z, avatars);
                if (active === settings.active) continue;
                settings.active = active;
                settings.globes[0].isVisible = !active;
                settings.globes[1].isVisible = active;
            }
        }

        function rebuildLightCells() {
            lightLayoutDirty = false;
            lampOrder = Array.from(gardenLanterns);
            const lamps = lampOrder.flatMap(([mesh, settings]) =>
                [mesh.position.x, mesh.position.y, mesh.position.z, settings.poleHeight, mesh.scaling.y]);
            const positions = getEngine().SetLampLayout(Float64Array.from(lamps));
            lampOrder.forEach(([, settings], i) => {
                settings.receivers = [];
                settings.position = { x: positions[i * 3], y: positions[i * 3 + 1], z: positions[i * 3 + 2] };
            });
        }

        // Both globe variants keep their light bindings even when hidden.
        function lightReceiver(mesh) {
            return !((mesh.isVisible === false && !lanternGlobes.has(mesh)) || mesh.infiniteDistance || mesh.material?.disableLighting ||
                mesh.isEnabled?.() === false || !mesh.getBoundingInfo);
        }

        function assignLampReceivers(meshes) {
            const candidates = [], bounds = [];
            for (const mesh of meshes) {
                if (!lightReceiver(mesh)) continue;
                const { minimumWorld: min, maximumWorld: max } = mesh.getBoundingInfo().boundingBox;
                candidates.push(mesh);
                bounds.push(min.x, min.z, max.x, max.z, mesh.name.startsWith('ground-') ? 1 : 0);
            }
            const pairs = getEngine().AssignLampReceivers(Float64Array.from(bounds));
            for (let i = 0; i < pairs.length; i += 2) {
                const mesh = candidates[pairs[i]];
                // The terrain keeps several lamps plus the sun and sky.
                if (bounds[pairs[i] * 5 + 4] && mesh.material && mesh.material.maxSimultaneousLights < groundLampLimit + 2)
                    mesh.material.maxSimultaneousLights = groundLampLimit + 2;
                lampOrder[pairs[i + 1]][1].receivers.push(mesh);
            }
        }

        function updateGardenLights() {
            const scene = getScene();
            if (!scene || !gardenLanterns.size) return;
            updateLanternActivation();
            if (lightLayoutDirty) rebuildLightCells();
            for (const settings of gardenLanterns.values()) settings.receivers.length = 0;
            assignLampReceivers(scene.meshes);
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

            // The engine (WorldPlacementTransform) clamps the scales, height, tint and yaw.
            const read = value => (Number.isFinite(value) ? value : NaN);
            const parameter = name => read(p.parameters?.[name]);
            const bounds = asset?.proto.getBoundingInfo().boundingBox;
            const [sx, sy, sz, yaw, tint] = getEngine().PlacementTransform(read(p.scale), read(p.rot), parameter('scaleX'),
                parameter('scaleY'), parameter('scaleZ'), parameter('heightM'), parameter('tintRgb'), parameter('rotationY'),
                bounds ? bounds.maximum.y - bounds.minimum.y : NaN);
            const lampSettings = lamp ? lanternSettings(p.parameters) : null;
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
