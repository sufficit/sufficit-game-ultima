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

    // Use original indexed triangles, UVs, normals and skin weights for the two grafts.
    // Outer vertices stay fixed so their silhouette joins the body at every setting.
    function extract(B,skin,name,triangles,control,weight) {
        const mesh=new B.Mesh('cast-'+name,skin.getScene());
        const vertices=[...new Set(triangles)], remap=new Map(vertices.map((v,i)=>[v,i]));
        for (const kind of skin.getVerticesDataKinds()) {
            const source=skin.getVerticesData(kind), stride=skin.getVertexBuffer(kind).getSize();
            const buffer=new Float32Array(vertices.length*stride);
            vertices.forEach((v,i)=>buffer.set(source.subarray(v*stride,(v+1)*stride),i*stride));
            mesh.setVerticesData(kind,buffer,false,stride);
        }
        mesh.setIndices(triangles.map(v=>remap.get(v)));
        mesh.sideOrientation=skin.sideOrientation;
        mesh.parent=skin.parent;
        mesh.skeleton=skin.skeleton;
        mesh.material=skin.material;
        mesh.isPickable=false;
        return {mesh,control,weight,skin:true};
    }

    // Instances of the same verified GLB share the body index buffer. Only the
    // smaller, adjustable facial patches need private vertex data.
    const partitions=new WeakMap();
    function splitBody(B,skin) {
        const source=skin.geometry, cached=partitions.get(source);
        if (cached && !cached.body.isDisposed()) {
            cached.body.applyToMesh(skin);
            return cached;
        }
        const positions=skin.getVerticesData(B.VertexBuffer.PositionKind), indices=skin.getIndices();
        const lists={body:[],nose:[],lips:[]};
        for(let i=0;i<indices.length;i+=3) {
            const a=indices[i], b=indices[i+1], c=indices[i+2];
            const center=k=>(positions[3*a+k]+positions[3*b+k]+positions[3*c+k])/3;
            const x=Math.abs(center(0)), y=center(1), z=center(2);
            let part='body';
            if(z>.12 && x<.028 && y>1.524 && y<1.579) part='nose';
            if(z>.12 && x<.031 && y>1.491 && y<=1.524) part='lips';
            lists[part].push(a,b,c);
        }
        skin.makeGeometryUnique();
        skin.setIndices(lists.body);
        const result={body:skin.geometry,nose:lists.nose,lips:lists.lips};
        partitions.set(source,result);
        return result;
    }

    function prepareFace(B,{skin,accents}) {
        const lists=splitBody(B,skin);
        const bell=(x,y,rx,ry)=>Math.max(0,1-(x/rx)**2-(y/ry)**2)**2;
        const parts=[
            extract(B,skin,'nose',lists.nose,'noseProjection',(x,y)=>[0,0,.006*bell(x,y-1.54,.018,.014)]),
            extract(B,skin,'lips',lists.lips,'lipFullness',(x,y)=>[0,(y-1.508)*.18*bell(x,y-1.508,.022,.012),.004*bell(x,y-1.508,.022,.012)])
        ];
        for(const [name,control,weight] of [
            ['avatar-eyes','eyeDepth',()=>[0,0,.0018]],
            ['avatar-brows','browLift',()=>[0,.003,0]],
            ['avatar-lashes','lashLength',(x,y,z)=>[0,(y-1.574)*.12,(z-.128)*.15]]
        ]) if(accents[name]) parts.push({mesh:accents[name],control,weight});
        return parts;
    }

    // Shape the lower jaw on both meshes that share its vertices. The mask
    // vanishes at the cheeks and before the neck, retaining the rig and eyewear fit.
    function jawWidth(x,y,z) {
        const area=Math.max(0,1-((y-1.493)/.04)**2)**2;
        const front=Math.min(1,Math.max(0,(z-.024)/.070));
        return x*.18*area*front;
    }

    // Stable, subtle neutral variations for roster entries that send no settings.
    function defaultAmount(id,control) {
        let hash=2166136261;
        for (const ch of id+'|'+control) hash=Math.imul(hash^ch.charCodeAt(0),16777619);
        return ((hash>>>0)/4294967295-.5)*.85;
    }

    // A signed control is relative to the author's neutral mesh, never the last update.
    function adjustFeature(B,part,value,jaw=0,nose=0) {
        const amount=Number.isFinite(value)?Math.max(-1,Math.min(1,value)):0;
        if(amount===(part.amount??0) && jaw===(part.jaw??0) && nose===(part.nose??0)) return;
        const mesh=part.mesh, kind=B.VertexBuffer.PositionKind;
        if (!part.base) {
            if (!part.skin) mesh.makeGeometryUnique();
            part.base=mesh.getVerticesData(kind).slice();
        }
        const points=part.base.slice();
        for(let i=0;i<points.length;i+=3) {
            const x=points[i], y=points[i+1], z=points[i+2];
            if (jaw) points[i]+=jaw*jawWidth(x,y,z);
            if (nose) points[i]+=nose*x*.22*Math.max(0,1-(x/.019)**2-((y-1.541)/.015)**2)**2;
            if (amount) {
                const delta=part.weight(x,y,z);
                for(let k=0;k<3;k++) points[i+k]+=amount*delta[k];
            }
        }
        mesh.setVerticesData(kind,points);
        mesh.refreshBoundingInfo();
        part.amount=amount;
        part.jaw=jaw;
        part.nose=nose;
    }

    scope.applyCastPortrait = function (B, member, entry, profile, identity) {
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
        const { skin, original } = rig.castSurface;
        const face = image(profile?.face,'png');
        const surface=rig.castSurface;
        const feminine=profile?.faceStyle==='feminine';
        const style=['bob','short'].includes(profile?.hairStyle) ? profile.hairStyle : undefined;
        scope.updateCastHeadwear(B,rig,face,profile?.eyewear,style,profile,identity);
        rig.castFace = face;
        const parts = surface.parts ??= prepareFace(B,surface);
        const control = key => {
            const value=profile?.features?.[key] ?? surface.portraitFeatures?.[key];
            return Number.isFinite(value) ? Math.min(1,Math.max(-1,value)) : null;
        };
        const jaw=control('jawWidth') ?? (feminine ? -.6 : 0);
        const nose=control('noseWidth') ?? (feminine ? -.3 : 0);
        const jawBody=surface.jawBody ??= {mesh:skin,weight:()=>[0,0,0]};
        adjustFeature(B,jawBody,0,jaw);
        for (const part of parts) {
            part.neutral ??= defaultAmount(rig.root.name,part.control);
            const lift=feminine ? {browLift:.35,lashLength:.6,lipFullness:.35}[part.control] ?? 0 : 0;
            adjustFeature(B,part,control(part.control) ?? part.neutral+lift,part.skin ? jaw : 0,
                part.control==='noseProjection' ? nose : 0);
        }
        const tone = profile?.skin;
        if (rig.castTone === tone) return;
        rig.castTone = tone;
        rig.portraitMaterial?.dispose();
        skin.material = original;
        rig.portraitMaterial = null;
        if (Number.isInteger(tone) && tone >= 0 && tone <= 0xffffff) {
            const material = original.clone('cast-portrait-skin', false);
            material.albedoColor = scope.UltimaCharacterAppearance.skinTint(B,
                { red:(tone>>16)/255, green:((tone>>8)&255)/255, blue:(tone&255)/255 }, [217/255,157/255,129/255]);
            skin.material = rig.portraitMaterial = material;
        }
        for (const part of parts) if (part.skin) part.mesh.material=skin.material;
    };
})(globalThis);
