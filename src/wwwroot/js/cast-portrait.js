// Optional images supplied by the embedding scene. No network address or
// credential crosses the cast boundary. Skin coordinates are in bind-pose meters
// for the verified Innerscene model, with the nose pointing along positive Z.
(function (scope) {
    'use strict';

    function image(value, mime) {
        const prefix = 'data:image/' + mime + ';base64,';
        return typeof value === 'string' && value.length <= 65536 && value.startsWith(prefix) &&
            /^[A-Za-z0-9+/]+=*$/.test(value.slice(prefix.length)) ? value : null;
    }

    function paint(B, mesh, data, invertY = false) {
        const scene = mesh.getScene();
        const texture = new B.Texture(data, scene, true, invertY);
        texture.hasAlpha = true;
        const material = new B.StandardMaterial('cast-portrait', scene);
        material.diffuseTexture = texture;
        material.useAlphaFromDiffuseTexture = true;
        material.specularColor = B.Color3.Black();
        mesh.material = material;
        mesh.isPickable = false;
        mesh.onDisposeObservable.addOnce(() => { material.dispose(); texture.dispose(); });
        return material;
    }

    function patch(B, skin, face) {
        const pos = skin.getVerticesData(B.VertexBuffer.PositionKind), triangles = skin.getIndices();
        const indices = [], uv = new Float32Array(pos.length / 3 * 2);
        for (let i = 0; i < triangles.length; i += 3) {
            const a = triangles[i], b = triangles[i+1], c = triangles[i+2];
            const front = v => pos[v*3+2] > .091 && pos[v*3+1] > 1.445 && pos[v*3+1] < 1.658;
            if (front(a) && front(b) && front(c)) indices.push(a,b,c);
        }
        if (!indices.length) return;
        for (let i = 0; i < pos.length / 3; i++) {
            // glTF positive X is the viewer's right when looking into the face.
            uv[i*2] = .5 + pos[i*3]/.155;
            uv[i*2+1] = (1.648-pos[i*3+1])/.199;
        }
        const overlay = skin.clone('cast-face', skin.parent, true);
        overlay.makeGeometryUnique();
        overlay.setIndices(indices);
        overlay.setVerticesData(B.VertexBuffer.UVKind, uv);
        const mat = paint(B, overlay, face);
        // Portrait pixels already include the lighting of the original artwork.
        // Fill shadows gently while retaining the scene's directional light.
        const fill = mat.diffuseTexture.clone();
        fill.level = .36;
        mat.emissiveTexture = fill;
        overlay.onDisposeObservable.addOnce(() => fill.dispose());
        mat.zOffset = -2;
        mat.diffuseTexture.wrapU = mat.diffuseTexture.wrapV = B.Texture.CLAMP_ADDRESSMODE;
        return overlay;
    }

    scope.applyCastPortrait = function (B, member, entry, profile) {
        const badge = image(profile?.badge,'jpeg');
        if (member.badge !== badge) {
            member.badgeMesh?.dispose();
            member.badgeMesh = null;
            member.badge = badge;
            if (badge) {
                const mesh = B.MeshBuilder.CreatePlane('cast-profile', { size: .36 }, entry.label.getScene());
                mesh.parent = entry.label;
                mesh.position.set(0,.32,0);
                mesh.layerMask = entry.label.layerMask;
                const mat = paint(B, mesh, badge, true);
                mat.disableLighting = true;
                mat.emissiveColor = B.Color3.White();
                member.badgeMesh = mesh;
            }
        }
        const rig = entry.rig;
        rig.castProfile = profile;
        if (!rig.castSurface) return;
        const { skin, original, accents } = rig.castSurface;
        const face = image(profile?.face,'png');
        scope.updateCastHeadwear(B,rig,face,profile?.eyewear);
        const tone = profile?.skin;
        if (rig.castFace === face && rig.castTone === tone) return;
        rig.castFace = face;
        rig.castTone = tone;
        rig.overlay?.dispose();
        skin.material = original;
        rig.portraitMaterial?.dispose();
        rig.portraitMaterial = null;
        rig.overlay = face && patch(B,skin,rig.castSurface.cleaned || face);
        for (const mesh of accents) mesh.setEnabled(!rig.overlay);
        if (rig.overlay && Number.isInteger(tone) && tone >= 0 && tone <= 0xffffff) {
            const material = original.clone('cast-portrait-skin', false);
            material.albedoColor = scope.UltimaCharacterAppearance.skinTint(B,
                { red:(tone>>16)/255, green:((tone>>8)&255)/255, blue:(tone&255)/255 }, [217/255,157/255,129/255]);
            skin.material = rig.portraitMaterial = material;
        }
    };
})(globalThis);
