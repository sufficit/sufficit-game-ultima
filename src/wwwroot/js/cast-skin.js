// Cast actors share the verified player model's geometry and textures. Each actor
// owns a skeleton driven by the same remote rig that handles its seat and gait.
(function (scope) {
    'use strict';

    scope.createCastSkins = function (B, getScene, loadSkin) {
        let template;
        const materials = new Map();
        const slots = ['outfit-shirt', 'outfit-trousers', 'outfit-boots', 'avatar-skin', 'avatar-hair'];

        async function load() {
            const bytes = await loadSkin(), scene = getScene();
            return scope.UltimaCharacterSkinPreview.load(B, scene, bytes, container => {
                scope.UltimaCharacterAppearance.hideCoveredSkin(B, container, container.skeletons[0]);
                // Cast garments follow the skeleton without the player's wind simulation.
                for (const mesh of container.meshes) mesh.morphTargetManager = null;
                scene.onDisposeObservable.addOnce(() => { container.dispose(); materials.clear(); });
                return container;
            });
        }

        function tinted(original, packed, slot) {
            const key = original.uniqueId + ':' + packed;
            if (materials.has(key)) return materials.get(key);
            const rgb = B.Color3.FromInts(packed >> 16, (packed >> 8) & 255, packed & 255);
            const material = original.clone('cast-' + key, false);
            material.albedoColor = slot === 3
                ? scope.UltimaCharacterAppearance.skinTint(B, { red: rgb.r, green: rgb.g, blue: rgb.b }, [217 / 255, 157 / 255, 129 / 255])
                : rgb.toLinearSpace().scale(slot === 4 ? 1.9 : 1);
            materials.set(key, material);
            return material;
        }

        async function attach(rig, colors) {
            // Capture neutral driver transforms before the asynchronous model load and first gait tick.
            const inverse = rig.root.computeWorldMatrix(true).clone().invert();
            const joints = scope.UltimaCharacterSkinPreview.drivers(rig).filter(([, node]) => node)
                .map(([name, driver, arm, elbow]) => ({ name, driver, arm, elbow,
                    inverseRest: driver.computeWorldMatrix(true).multiply(inverse).invert() }));
            let instance;
            try {
                template ??= load().catch(error => { template = null; throw error; });
                const container = await template;
                if (rig.root.isDisposed()) return;
                instance = container.instantiateModelsToScene(name => rig.root.name + '-' + name, false, { doNotInstantiate: true });
                const root = instance.rootNodes[0], skeleton = instance.skeletons[0];
                root.parent = rig.root;
                // Preserve the imported handedness transform while matching the 1.75 m remote rig.
                root.scaling.scaleInPlace(1.75 / 1.6803);
                const accents = {};
                for (const mesh of root.getChildMeshes()) {
                    mesh.isPickable = false;
                    const name = mesh.material?.name;
                    if (name === 'outfit-hood') mesh.setEnabled(false);
                    const slot = name === 'avatar-brows' ? 4 : slots.indexOf(name);
                    if (slot >= 0) mesh.material = tinted(mesh.material, colors[slot], slot);
                    if (name === 'avatar-hair') rig.castHair = mesh;
                    if (slot === 3) rig.castSurface = { skin: mesh, original: mesh.material, accents };
                    if (['avatar-brows', 'avatar-eyes', 'avatar-lashes'].includes(name)) accents[name] = mesh;
                }
                rig.root.computeWorldMatrix(true).invertToRef(inverse);
                for (const joint of joints) {
                    joint.target = skeleton.bones.find(b => b.name === joint.name)?.getTransformNode();
                    joint.rest = joint.target.computeWorldMatrix(true).multiply(inverse);
                    if (joint.arm) joint.rest.multiplyToRef(B.Matrix.RotationZ(joint.arm), joint.rest);
                    if (joint.elbow) joint.rest.multiplyToRef(B.Matrix.RotationX(joint.elbow), joint.rest);
                }
                const local = new B.Matrix(), delta = new B.Matrix(), desired = new B.Matrix(), parent = new B.Matrix();
                const restY = root.position.y, restZ = root.position.z;
                const lastRotation = new Float64Array(joints.length * 3);
                let lastSeat;
                // Root motion carries the skeleton unchanged. Refit bones only after a local pose change.
                // The remote rig uses Euler angles, so a 0.005 rad threshold is below a pixel at desk distance.
                rig.castSkin = seat => {
                    let changed = seat !== lastSeat;
                    for (let i = 0; !changed && i < joints.length; i++) {
                        const r = joints[i].driver.rotation, slot = i * 3;
                        if (joints[i].driver === rig.root) continue;
                        changed = Math.abs(r.x - lastRotation[slot]) > .005 || Math.abs(r.y - lastRotation[slot + 1]) > .005 ||
                            Math.abs(r.z - lastRotation[slot + 2]) > .005;
                    }
                    if (!changed) return;
                    lastSeat = seat;
                    root.position.y = restY - (seat ? (seat.slide < 0 ? .12 : .23) : 0);
                    root.position.z = restZ + (seat?.slide ?? 0);
                    const world = rig.root.computeWorldMatrix(true);
                    world.invertToRef(inverse);
                    for (const [index, joint] of joints.entries()) {
                        joint.driver.rotation.toArray(lastRotation, index * 3);
                        joint.driver.computeWorldMatrix(true).multiplyToRef(inverse, local);
                        joint.inverseRest.multiplyToRef(local, delta);
                        joint.rest.multiplyToRef(delta, desired);
                        desired.multiplyToRef(world, local);
                        joint.target.parent.computeWorldMatrix(true).invertToRef(parent);
                        local.multiplyToRef(parent, desired);
                        desired.decompose(undefined, joint.target.rotationQuaternion, undefined);
                    }
                };
                rig.castSkin(null);
                rig.refreshPortrait?.();
                for (const mesh of rig.shadowMeshes) mesh.visibility = 0;
                rig.face.setEnabled(false);
                rig.eyes.setEnabled(false);
                rig.root.onDisposeObservable.addOnce(() => { rig.portraitMaterial?.dispose(); instance.dispose(); });
            } catch (error) {
                rig.castSkin = null;
                instance?.dispose();
                if (!rig.root.isDisposed()) console.warn('Cast skin unavailable:', error.message);
            }
        }

        return { attach };
    };
})(globalThis);
