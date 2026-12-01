(function (root) {
    'use strict';

    function drivers(rig) {
        return [
            ['pelvis', rig.root], ['spine_01', rig.upper], ['spine_03', rig.chest], ['head', rig.head],
            ...rig.legs.flatMap((leg, index) => {
                const side = index === 0 ? 'l' : 'r';
                // Rest adduction is in actor space and mirrored across the body.
                const armRest = index === 0 ? .575 : -.575;
                return [
                    ['clavicle_' + side, rig.clavicles[index]],
                    ['upperarm_' + side, rig.shoulders[index], armRest],
                    ['lowerarm_' + side, rig.elbows[index], armRest, 0.59],
                    ['hand_' + side, rig.wrists[index], armRest, 0.59],
                    ['thigh_' + side, leg.hip],
                    ['calf_' + side, leg.knee],
                    ['foot_' + side, leg.ankle]
                ];
            })
        ];
    }

    function bindFingers(BABYLON, skeleton, actor) {
        const digitCurls = [
            ['index', [.15, .25, .10]], ['middle', [.19, .29, .13]],
            ['ring', [.23, .34, .15]], ['pinky', [.28, .38, .17]], ['thumb', [.08, .13, .07]]
        ];
        const joint = name => skeleton.bones.find(bone => bone.name === name)?.getTransformNode();
        const position = node => node.computeWorldMatrix(true).getTranslation();
        const delta = new BABYLON.Quaternion();
        const hands = ['l', 'r'].map((side, index) => {
            const wrist = position(joint('hand_' + side));
            const middle = position(joint('middle_01_' + side)).subtract(wrist);
            const across = position(joint('index_01_' + side)).subtract(position(joint('pinky_01_' + side)));
            const palm = BABYLON.Vector3.Cross(across, middle).normalize();
            const inward = BABYLON.Vector3.TransformNormal(new BABYLON.Vector3(index === 0 ? 1 : -1, 0, 0), actor);
            if (BABYLON.Vector3.Dot(palm, inward) < 0) palm.negateInPlace();
            const center = position(joint('middle_02_' + side)).subtract(position(joint('middle_01_' + side)));
            const planar = direction => direction.subtract(palm.scale(BABYLON.Vector3.Dot(direction, palm))).normalize();
            const forward = planar(center);
            return digitCurls.flatMap(([digit, curls]) => {
                const chain = curls.map((_, segment) => joint(digit + '_0' + (segment + 1) + '_' + side));
                return chain.map((node, segment) => {
                    const next = Math.min(segment + 1, 2), previous = Math.min(segment, 1);
                    const along = position(chain[next]).subtract(position(chain[previous]));
                    const inverse = node.computeWorldMatrix(true).clone().invert();
                    // Compute the curl axis in bone space, including the imported mirror transform.
                    const axis = BABYLON.Vector3.Cross(BABYLON.Vector3.TransformNormal(along, inverse),
                        BABYLON.Vector3.TransformNormal(palm, inverse)).normalize();
                    const rest = node.rotationQuaternion.clone();
                    if (segment === 0 && digit !== 'thumb') {
                        // Bring the fingers toward the middle finger within the palm plane.
                        const direction = planar(along);
                        const separation = Math.atan2(BABYLON.Vector3.Dot(palm, BABYLON.Vector3.Cross(direction, forward)),
                            BABYLON.Vector3.Dot(direction, forward));
                        const localPalm = BABYLON.Vector3.TransformNormal(palm, inverse).normalize();
                        const handedness = inverse.determinant() < 0 ? -1 : 1;
                        BABYLON.Quaternion.RotationAxisToRef(localPalm,
                            handedness * Math.max(-.28, Math.min(.28, separation * .80)), delta);
                        rest.multiplyInPlace(delta);
                    }
                    return { node, axis, rest, curl: curls[segment], channel: index * 3 + segment,
                        response: digit === 'thumb' ? .38 : 1 };
                });
            });
        });
        return angles => {
            for (const hand of hands) {
                for (const { node, axis, rest, curl, channel, response } of hand) {
                    BABYLON.Quaternion.RotationAxisToRef(axis, curl + angles[channel] * response, delta);
                    rest.multiplyToRef(delta, node.rotationQuaternion);
                }
            }
        };
    }

    function fitLegs(BABYLON, rig, visual, targets, solve) {
        const point = new BABYLON.Vector3(), from = new BABYLON.Vector3(), to = new BABYLON.Vector3(), start = new BABYLON.Vector3();
        const delta = new BABYLON.Quaternion();
        const rotation = new BABYLON.Matrix(), desired = new BABYLON.Matrix(), inverseParent = new BABYLON.Matrix();
        const input = new Float64Array(30);
        const legs = rig.legs.map((leg, index) => {
            const side = index === 0 ? 'l' : 'r';
            const find = prefix => targets.find(binding => binding.name === prefix + side);
            const foot = find('foot_');
            // The baked boot sole rests 20 mm below the upright reference floor.
            // Calibrate the imported target in metres without moving the gameplay contact.
            const rise = foot.rest.getTranslationToRef(point).y - foot.driverRestY + .020 * visual.scaling.y;
            return { hip: find('thigh_').target, knee: find('calf_').target, ankle: foot.target,
                driver: leg.ankle, rise, sole: new BABYLON.Matrix() };
        });

        function orient(node, world) {
            node.parent.computeWorldMatrix(true).invertToRef(inverseParent);
            world.multiplyToRef(inverseParent, desired);
            desired.decompose(undefined, node.rotationQuaternion, undefined);
        }

        function aim(node, child, target) {
            node.computeWorldMatrix(true).getTranslationToRef(start);
            child.computeWorldMatrix(true).getTranslationToRef(from).subtractInPlace(start).normalize();
            to.copyFrom(target).subtractInPlace(start).normalize();
            BABYLON.Quaternion.FromUnitVectorsToRef(from, to, delta);
            BABYLON.Matrix.FromQuaternionToRef(delta, rotation);
            node.getWorldMatrix().multiplyToRef(rotation, desired);
            orient(node, desired);
        }

        // lift scales the pelvis correction; authored poses that place the legs themselves pass less than 1.
        return function alignFeet(support, delta, lift = 1) {
            const yaw = rig.root.rotation.y;
            for (let index = 0; index < legs.length; index++) {
                const { hip, knee, ankle, driver, rise, sole } = legs[index];
                const offset = index * 15;
                hip.computeWorldMatrix(true).getTranslationToRef(point).toArray(input, offset);
                knee.computeWorldMatrix(true).getTranslationToRef(point).toArray(input, offset + 3);
                sole.copyFrom(ankle.computeWorldMatrix(true)).getTranslationToRef(point).toArray(input, offset + 6);
                driver.computeWorldMatrix(true).getTranslationToRef(point);
                point.y += rise;
                point.toArray(input, offset + 9);
                point.set(Math.sin(yaw), 0, Math.cos(yaw)).toArray(input, offset + 12);
            }
            const output = solve(input, rig.root.position.y, support, rig.gaitWeight, delta);
            visual.position.y += output[12] * lift;
            for (let index = 0; index < legs.length; index++) {
                const { hip, knee, ankle, sole } = legs[index];
                aim(hip, knee, point.fromArray(output, index * 6));
                aim(knee, ankle, point.fromArray(output, index * 6 + 3));
                orient(ankle, sole);
            }
        };
    }

    // The complete body used to stay under the garments and showed through them: the big toe
    // through the boot tip, the knees through the trousers when kneeling. Trousers and boots are
    // always worn, so the body drops the triangles they cover: every triangle on a toe bone, and
    // those wholly on the thigh, calf and foot bones (the border with the pelvis stays).
    function hideCoveredSkin(BABYLON, container, skeleton) {
        const index = names => new Set(names.flatMap(name => ['_l', '_r'].map(side =>
            skeleton.bones.findIndex(bone => bone.name === name + side))));
        const toes = index(['ball']), legs = index(['ball', 'foot', 'calf', 'thigh']);
        const { MatricesIndicesKind, MatricesWeightsKind } = BABYLON.VertexBuffer;
        for (const mesh of container.meshes) {
            if (mesh.material?.name !== 'avatar-skin' || !mesh.isVerticesDataPresent(MatricesIndicesKind)) continue;
            const joints = mesh.getVerticesData(MatricesIndicesKind), weights = mesh.getVerticesData(MatricesWeightsKind);
            const lead = vertex => {
                let slot = 0;
                for (let other = 1; other < 4; other++) if (weights[vertex * 4 + other] > weights[vertex * 4 + slot]) slot = other;
                return joints[vertex * 4 + slot];
            };
            const indices = mesh.getIndices(), kept = [];
            for (let i = 0; i < indices.length; i += 3) {
                const bones = [lead(indices[i]), lead(indices[i + 1]), lead(indices[i + 2])];
                if (!bones.some(bone => toes.has(bone)) && !bones.every(bone => legs.has(bone))) kept.push(indices[i], indices[i + 1], indices[i + 2]);
            }
            if (kept.length < indices.length) mesh.setIndices(kept);
        }
    }

    function dress(BABYLON, container, visual, rig, chest, outfit, layer) {
        const color = rgb => BABYLON.Color3.FromInts(rgb >> 16, (rgb >> 8) & 255, rgb & 255).toLinearSpace();
        const names = ['outfit-shirt', 'outfit-trousers', 'outfit-boots'];
        for (let slot = 0; slot < names.length; slot++) {
            const material = container.materials.find(item => item.name === names[slot]);
            if (material) material.albedoColor = color(outfit[slot]);
        }
        const hoodMaterial = container.materials.find(item => item.name === 'outfit-hood');
        if (hoodMaterial) hoodMaterial.albedoColor = color(outfit[0]);
        const skin = container.materials.find(item => item.name === 'avatar-skin');
        const tone = rig.body.skin;
        if (skin && tone) skin.albedoColor = new BABYLON.Color3(tone.red, tone.green, tone.blue).toLinearSpace();
        if (!outfit[3]) return null;
        const scene = visual.getScene();
        const anchor = new BABYLON.TransformNode('outfit-scarf-anchor', scene);
        anchor.parent = visual;
        anchor.position.set(-.03, 1.40, -.088);
        anchor.setParent(chest);
        const tail = new BABYLON.TransformNode('outfit-scarf-hinge', scene);
        tail.parent = rig.root;
        // A short folded end: thick enough to read as cloth from the side, not as a strap.
        const ribbon = BABYLON.MeshBuilder.CreateBox('outfit-scarf-tail', { width: .07, height: .20, depth: .022 }, scene);
        ribbon.parent = tail;
        ribbon.position.y = -.10;
        ribbon.layerMask = layer;
        ribbon.isPickable = false;
        // The scarf shares the shirt's lit fabric material, lightened to stand apart, instead of an unlit colour.
        const shirt = container.materials.find(item => item.name === 'outfit-shirt');
        const material = shirt.clone('outfit-scarf-color');
        material.albedoColor = BABYLON.Color3.Lerp(shirt.albedoColor, BABYLON.Color3.White(), .22);
        ribbon.material = material;
        // Wrapped against the neck and resting on the shoulders: a wide, flattened roll.
        const collar = BABYLON.MeshBuilder.CreateTorus('outfit-scarf-collar', { diameter: .15, thickness: .062, tessellation: 20 }, scene);
        collar.parent = visual;
        collar.position.set(0, 1.418, .012);
        collar.scaling.set(1, .72, 1.12);
        collar.layerMask = layer;
        collar.isPickable = false;
        collar.material = material;
        collar.setParent(chest);
        const inverse = new BABYLON.Matrix(), point = new BABYLON.Vector3();
        return (support, angle) => {
            anchor.computeWorldMatrix(true).getTranslationToRef(point);
            rig.root.computeWorldMatrix(true).invertToRef(inverse);
            BABYLON.Vector3.TransformCoordinatesToRef(point, inverse, tail.position);
            // The loose end hangs in gravity space even when the chest lies flat.
            tail.scaling.setAll(Math.min(visual.scaling.y, Math.max(.05, (point.y - support) / .20)));
            tail.rotation.x = Math.max(.06, angle);
        };
    }

    // Authored poses replace these joints. The legs keep the gameplay contact solve.
    const POSED_JOINTS = new Set(['pelvis', 'spine_01', 'spine_03', 'head',
        'clavicle_l', 'upperarm_l', 'lowerarm_l', 'hand_l', 'clavicle_r', 'upperarm_r', 'lowerarm_r', 'hand_r']);
    // Authored actions such as kneeling also pose the legs, after the contact solve.
    const POSED_LEGS = new Set(['thigh_l', 'calf_l', 'foot_l', 'thigh_r', 'calf_r', 'foot_r']);
    // Values before the joint data in each authored frame: pose, pelvis and leg weights.
    const POSE_HEADER = 4;

    // poseJoints lists the joints of each authored pose frame in order (PlayerAuthoredPoses.Joints).
    // setBindRotations receives each pose joint's actor-space bind rotation (x, y, z, w; NaN if absent).
    // placeSkin(posture, support, rootY, floorOffset, scaleY, height, authored, cloth) is the engine's PlayerSkinPlacement.
    function prepare(BABYLON, rig, solveLegs, outfit, variant, poseJoints = [], setBindRotations = () => {}, correctArms = null, restFit = null,
        placeSkin = null) {
        const pose = { current: new BABYLON.Quaternion(), target: new BABYLON.Quaternion(),
            scale: new BABYLON.Vector3(), translation: new BABYLON.Vector3() };
        const actorInverse = new BABYLON.Matrix();
        const actorLocal = new BABYLON.Matrix();
        const transform = new BABYLON.Matrix();
        const desired = new BABYLON.Matrix();
        const parentInverse = new BABYLON.Matrix();
        const position = new BABYLON.Vector3();
        rig.root.computeWorldMatrix(true).invertToRef(actorInverse);
        const driverRest = drivers(rig).map(([name, node, armRest, forearmRest]) => {
            node.computeWorldMatrix(true).multiplyToRef(actorInverse, actorLocal);
            return { name, node, armRest, forearmRest, driverRestY: actorLocal.getTranslationToRef(position).y,
                inverseRest: actorLocal.invertToRef(new BABYLON.Matrix()) };
        });

        return function bind(container, shadows, layer) {
            const skeleton = container.skeletons[0];
            if (container.skeletons.length !== 1 || skeleton.bones.length !== 53) {
                throw new Error('Unexpected Innerscene skeleton');
            }

            const targets = driverRest.map(binding => {
                const target = skeleton.bones.find(bone => bone.name === binding.name)?.getTransformNode();
                if (!target?.rotationQuaternion) throw new Error('Missing skin joint: ' + binding.name);
                return { ...binding, target };
            });
            rig.skinHands = ['hand_l', 'hand_r'].map(name => targets.find(binding => binding.name === name).target);
            const importedRoot = container.rootNodes[0];
            const hood = container.meshes.find(mesh => mesh.material?.name === 'outfit-hood');
            hood?.setEnabled(variant === 'hoodie');
            const visual = new BABYLON.TransformNode('innerscene-player-preview', rig.root.getScene());
            visual.parent = rig.root;
            visual.scaling.setAll(rig.body.height / 1.6803);
            visual.position.y = -rig.body.floorOffset;
            // Babylon validates the container hierarchy before the external rig adopts the root.
            container.addAllToScene();
            importedRoot.parent = visual;
            rig.root.computeWorldMatrix(true).invertToRef(actorInverse);
            for (const binding of targets) {
                binding.rest = binding.target.computeWorldMatrix(true).multiply(actorInverse);
                // The bind pose in actor space matches the authored clips' rest pose.
                binding.bind = binding.rest.clone();
                binding.poseIndex = poseJoints.findIndex(name => name.toLowerCase() === binding.name.toLowerCase());
                binding.posedLeg = POSED_LEGS.has(binding.name);
                binding.posedArm = !!binding.armRest || binding.name.startsWith('clavicle_');
                // Lower each arm from the source A-pose around actor Z before applying gait deltas.
                if (binding.armRest) binding.rest.multiplyToRef(BABYLON.Matrix.RotationZ(binding.armRest), binding.rest);
                // The source forearms start flexed. Keep a slight bend when the hands hang at rest.
                if (binding.forearmRest) binding.rest.multiplyToRef(BABYLON.Matrix.RotationX(binding.forearmRest), binding.rest);
            }
            const bindRotations = new Float64Array(poseJoints.length * 4).fill(NaN);
            for (const binding of targets) {
                if (binding.poseIndex < 0) continue;
                binding.bind.decompose(undefined, pose.target, undefined);
                pose.target.toArray(bindRotations, binding.poseIndex * 4);
            }
            setBindRotations(bindRotations);
            const curlFingers = bindFingers(BABYLON, skeleton, rig.root.getWorldMatrix());
            const clearArms = correctArms && root.UltimaArmClearance.bind(BABYLON, skeleton, correctArms);
            // restFit: { joints, segments, solve } from the engine's supine fit (PlayerRestFit).
            const restOnFloor = root.UltimaCharacterRestPose.bind(BABYLON, skeleton, visual, rig.root, restFit);
            const alignFeet = fitLegs(BABYLON, rig, visual, targets, solveLegs);
            hideCoveredSkin(BABYLON, container, skeleton);

            // Let Babylon deform the display mesh. The procedural rig still provides all contacts and hitboxes.
            for (const mesh of container.meshes) {
                mesh.layerMask = layer;
                mesh.isPickable = false;
                if (mesh.skeleton && mesh.isEnabled() && rig.castsShadow) shadows?.addShadowCaster(mesh);
            }
            // Engine fabric slot per garment: shirt, trousers and hood (PlayerSkinPlacement).
            const fabricSlots = { 'outfit-shirt': 0, 'outfit-trousers': 1, 'outfit-hood': 2 };
            const fabric = container.meshes.filter(mesh => mesh.isEnabled() && fabricSlots[mesh.material?.name] !== undefined)
                .map(mesh => ({
                    slot: fabricSlots[mesh.material.name],
                    targets: Array.from({ length: 7 }, (_, index) => mesh.morphTargetManager.getTarget(index))
                }));
            const scarf = dress(BABYLON, container, visual, rig,
                targets.find(binding => binding.name === 'spine_03').target, outfit, layer);
            for (const mesh of rig.shadowMeshes) {
                mesh.visibility = 0;
                shadows?.removeShadowCaster(mesh);
            }
            // authored: [pose weight, pelvis weight, leg weight, arm weight, rotations..., pelvis translation], or null.
            // Turns the driven actor-space rotation toward the posed rotation from the engine.
            function blendPose(binding, authored, weight) {
                const offset = POSE_HEADER + binding.poseIndex * 4;
                // The engine composes the bind rotation with the clip delta (PlayerAuthoredLayers).
                pose.target.set(authored[offset], authored[offset + 1], authored[offset + 2], authored[offset + 3]);
                desired.decompose(pose.scale, pose.current, pose.translation);
                BABYLON.Quaternion.SlerpToRef(pose.current, pose.target, weight, pose.current);
                BABYLON.Matrix.ComposeToRef(pose.scale, pose.current, pose.translation, desired);
            }

            const placementPosture = new Float64Array(7), placementAuthored = new Float64Array(5);
            return function update(support, delta, posture, cloth, floor, authored = null) {
                const [, elevation, crouch, prone, sit, , tuck, crawl, fallYaw] = posture;
                const poseWeight = authored?.[0] ?? 0;
                // The engine (PlayerSkinPlacement) places the body and weighs the garment morphs.
                const end = authored?.length ?? 0;
                placementPosture.set([elevation, crouch, prone, sit, tuck, crawl, fallYaw]);
                placementAuthored.set(end ? [authored[0], authored[1], authored[end - 3], authored[end - 2], authored[end - 1]] : [0, 0, 0, 0, 0]);
                const placed = placeSkin(placementPosture, support, rig.root.position.y, rig.body.floorOffset, visual.scaling.y,
                    rig.body.height, placementAuthored, cloth);
                visual.position.set(rig.skinMotion.sway + placed[0], -rig.body.floorOffset + placed[1], placed[2]);
                visual.rotation.x = visual.rotation.y = 0;
                restOnFloor.reset();
                const actorWorld = rig.root.computeWorldMatrix(true);
                actorWorld.invertToRef(actorInverse);
                for (const binding of targets) {
                    const { name, node, target, inverseRest, rest } = binding;
                    // Work in actor space to carry source bind orientations, including the glTF handedness conversion.
                    if (name === 'pelvis') {
                        // Apply the visual pelvis before the leg solve. The gameplay rig's foot targets stay in place.
                        BABYLON.Matrix.RotationYawPitchRollToRef(rig.skinMotion.yaw, 0, rig.skinMotion.roll, actorLocal);
                    } else {
                        node.computeWorldMatrix(true).multiplyToRef(actorInverse, actorLocal);
                    }
                    inverseRest.multiplyToRef(actorLocal, transform);
                    rest.multiplyToRef(transform, desired);
                    const weight = binding.posedArm ? authored?.[3] ?? 0 : poseWeight;
                    if (weight > 0 && binding.poseIndex >= 0 && !binding.posedLeg) blendPose(binding, authored, weight);
                    target.parent.computeWorldMatrix(true).invertToRef(parentInverse);
                    desired.multiplyToRef(actorWorld, transform);
                    transform.multiplyToRef(parentInverse, desired);
                    // Preserve bind translations and scale. C# drives the rotation of each mapped joint.
                    desired.decompose(undefined, target.rotationQuaternion, undefined);
                }
                if (poseWeight > 0) clearArms?.(actorWorld, actorInverse);
                curlFingers(rig.skinMotion.fingerAngles);
                const legWeight = authored?.[2] ?? 0;
                if (placed[3] > 0) alignFeet(support + elevation - crouch, delta, 1 - legWeight);
                if (legWeight > 0) {
                    // Parents come first in targets, so each leg joint blends from its updated parent.
                    for (const binding of targets) {
                        if (!binding.posedLeg || binding.poseIndex < 0) continue;
                        binding.target.computeWorldMatrix(true).multiplyToRef(actorInverse, desired);
                        blendPose(binding, authored, legWeight);
                        binding.target.parent.computeWorldMatrix(true).invertToRef(parentInverse);
                        desired.multiplyToRef(actorWorld, transform);
                        transform.multiplyToRef(parentInverse, desired);
                        desired.decompose(undefined, binding.target.rotationQuaternion, undefined);
                    }
                }
                if (placed[4] > 0) {
                    visual.rotation.x = placed[5];
                    visual.position.y = placed[6];
                    visual.rotation.y = placed[7];
                    restOnFloor.apply(placed[8], floor + elevation, visual.rotation.y);
                }
                for (const { slot, targets } of fabric) {
                    const o = 9 + slot * 7;
                    for (let i = 0; i < 7; i++) targets[i].influence = placed[o + i];
                }
                scarf?.(support, cloth[0]);
            };
        };
    }

    async function load(BABYLON, scene, bytes, bind) {
        const url = URL.createObjectURL(new Blob([bytes], { type: 'model/gltf-binary' }));
        let container;
        try {
            container = await BABYLON.SceneLoader.LoadAssetContainerAsync(url, '', scene, undefined, '.glb');
            return bind(container);
        } catch (error) {
            container?.dispose();
            throw error;
        } finally {
            URL.revokeObjectURL(url);
        }
    }

    root.UltimaCharacterSkinPreview = { prepare, load };
})(globalThis);
