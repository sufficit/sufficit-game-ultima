// Purpose: player appearance on the skinned avatar: skin tone, garment colours, scarf and skin hidden under clothes.
(function (root) {
    'use strict';

    // Mean colour of the skin image (sRGB), a light complexion. The player's tone tints the image
    // relative to it, so the image keeps its detail and the profile keeps its colour.
    const SKIN_IMAGE_TONE = [216 / 255, 155 / 255, 128 / 255];

    function skinTint(BABYLON, tone, textured) {
        const wanted = new BABYLON.Color3(tone.red, tone.green, tone.blue).toLinearSpace();
        if (!textured) return wanted;
        const image = new BABYLON.Color3(...SKIN_IMAGE_TONE).toLinearSpace();
        return new BABYLON.Color3(Math.min(1.35, wanted.r / image.r), Math.min(1.35, wanted.g / image.g), Math.min(1.35, wanted.b / image.b));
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
        if (skin && tone) skin.albedoColor = skinTint(BABYLON, tone, !!skin.albedoTexture);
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

    root.UltimaCharacterAppearance = { dress, hideCoveredSkin, skinTint };
})(globalThis);
