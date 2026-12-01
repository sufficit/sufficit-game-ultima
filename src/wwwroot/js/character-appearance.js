// Purpose: player appearance on the skinned avatar: skin tone, garment colours, scarf and skin hidden under clothes.
(function (root) {
    'use strict';

    // Skin images by complexion with their mean colour (sRGB). The light one is inside the avatar file; the
    // others are fetched when a profile's tone is closer to them. The tone then tints the chosen image
    // relative to that mean, so the image keeps its detail and the profile keeps its colour.
    const SKIN_IMAGES = [
        { id: 'character.skin-light', tone: [217 / 255, 157 / 255, 129 / 255] },
        { id: 'character.skin-medium', tone: [195 / 255, 147 / 255, 124 / 255], file: 'assets/characters/skins/medium.jpg',
            sha256: 'e4eca875121ff87da7fd30535b50d75973c461f9e55cb451574e65cfc0ce9ddb' },
        { id: 'character.skin-dark', tone: [96 / 255, 64 / 255, 46 / 255], file: 'assets/characters/skins/dark.jpg',
            sha256: '7bd0301ad65bcce517475c3bbf2d9c57de9ebb6d697e8678650c2ecbf997715d' }
    ];

    // The image whose mean colour is nearest the profile's tone.
    function chooseSkin(tone) {
        const distance = image => Math.hypot(image.tone[0] - tone.red, image.tone[1] - tone.green, image.tone[2] - tone.blue);
        return tone ? SKIN_IMAGES.reduce((best, image) => distance(image) < distance(best) ? image : best) : SKIN_IMAGES[0];
    }

    function skinTint(BABYLON, tone, reference) {
        const wanted = new BABYLON.Color3(tone.red, tone.green, tone.blue).toLinearSpace();
        if (!reference) return wanted;
        const image = new BABYLON.Color3(...reference).toLinearSpace();
        return new BABYLON.Color3(Math.min(1.35, wanted.r / image.r), Math.min(1.35, wanted.g / image.g), Math.min(1.35, wanted.b / image.b));
    }

    // rig.skinImage is { tone, bytes } for a fetched complexion, or absent for the image in the avatar file.
    function paintSkin(BABYLON, container, rig) {
        const skin = container.materials.find(item => item.name === 'avatar-skin');
        if (!skin) return;
        const image = rig.skinImage;
        if (image?.bytes) {
            const url = URL.createObjectURL(new Blob([image.bytes], { type: 'image/jpeg' }));
            const texture = new BABYLON.Texture(url, skin.getScene(), false, false, BABYLON.Texture.TRILINEAR_SAMPLINGMODE,
                () => URL.revokeObjectURL(url), () => URL.revokeObjectURL(url));
            texture.name = image.id;
            skin.albedoTexture = texture;
        }
        const reference = skin.albedoTexture ? image?.tone ?? SKIN_IMAGES[0].tone : null;
        if (rig.body.skin) skin.albedoColor = skinTint(BABYLON, rig.body.skin, reference);
    }

    // Hair and eyebrow images are grey, so the profile's hair colour is the colour drawn.
    const HAIR_GAIN = 1.9;

    function tintHair(BABYLON, container, colour) {
        const tint = new BABYLON.Color3(colour.red, colour.green, colour.blue).toLinearSpace().scale(HAIR_GAIN);
        for (const name of ['avatar-hair', 'avatar-brows']) {
            const material = container.materials.find(item => item.name === name);
            if (material) material.albedoColor = tint;
        }
    }

    // The eye image has a brown iris. Its saturated pixels take the profile's eye colour at their own
    // brightness; the white of the eye, its veins and the pupil are not saturated and stay.
    function tintEyes(BABYLON, container, colour) {
        const material = container.materials.find(item => item.name === 'avatar-eyes');
        const source = material?.albedoTexture;
        if (!source) return;
        const apply = async () => {
            const { width, height } = source.getSize();
            const pixels = new Uint8Array((await source.readPixels()).buffer.slice(0));
            const eye = [colour.red, colour.green, colour.blue];
            for (let i = 0; i < pixels.length; i += 4) {
                const r = pixels[i] / 255, g = pixels[i + 1] / 255, b = pixels[i + 2] / 255, peak = Math.max(r, g, b);
                if (peak < .08) continue;
                const saturation = (peak - Math.min(r, g, b)) / peak;
                const weight = Math.min(1, Math.max(0, (saturation - .35) / .25));
                if (weight === 0) continue;
                const light = (.2126 * r + .7152 * g + .0722 * b) / .30;
                for (let channel = 0; channel < 3; channel++) {
                    const old = pixels[i + channel] / 255;
                    pixels[i + channel] = Math.round(255 * Math.min(1, old + (eye[channel] * light - old) * weight));
                }
            }
            const tinted = BABYLON.RawTexture.CreateRGBATexture(pixels, width, height, source.getScene(), true, false,
                BABYLON.Texture.TRILINEAR_SAMPLINGMODE);
            tinted.gammaSpace = source.gammaSpace;
            tinted.name = 'avatar-eyes-tinted';
            material.albedoTexture = material.emissiveTexture = tinted;
        };
        if (source.isReady()) void apply(); else source.onLoadObservable.addOnce(() => void apply());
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
        paintSkin(BABYLON, container, rig);
        if (rig.body.hair) tintHair(BABYLON, container, rig.body.hair);
        if (rig.body.eyes) tintEyes(BABYLON, container, rig.body.eyes);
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

    root.UltimaCharacterAppearance = { dress, hideCoveredSkin, chooseSkin, paintSkin, skinTint, tintHair, tintEyes };
})(globalThis);
