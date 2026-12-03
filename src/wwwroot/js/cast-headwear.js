// Optional scene-cast head accessories. Geometry uses the Innerscene model's
// bind-pose metres and follows its head joint in both rendering modes.
(function (scope) {
    'use strict';

    // Look for two outlined lenses joined at the nose. Dark pupils and brows
    // alone do not provide the lower and outer rim of each lens.
    function readFace(pixels) {
        const color = (x,y) => pixels.subarray((y*96+x)*4,(y*96+x)*4+4);
        const light = p => .25*p[0]+.6*p[1]+.15*p[2];
        const cheek = light(color(52,66));
        const dark = (x,y) => { const p=color(x,y); return p[3]>60 && light(p)<cheek*.64; };
        function band(x,lo,hi) {
            const rows = [];
            for (let y=lo;y<=hi;y++) if (dark(x,y)) rows.push(y);
            return rows.length ? rows[rows.length>>1] : null;
        }
        function lens(left,right) {
            const tops=[], bottoms=[];
            for (let x=left;x<=right;x++) {
                const top=band(x,24,40), bottom=band(x,47,60);
                if (top!==null && bottom!==null) { tops.push(top); bottoms.push(bottom); }
            }
            if (tops.length < (right-left)*.55) return null;
            return [tops.reduce((a,b)=>a+b)/tops.length,bottoms.reduce((a,b)=>a+b)/bottoms.length];
        }
        const left=lens(23,41), right=lens(62,77);
        const bridge=[46,48,50,52,54].filter(x=>band(x,30,41)!==null).length>=4;
        const edge=(lo,hi)=>{for(let x=lo;x<=hi;x++) if ([39,42,45,48].filter(y=>dark(x,y)).length>=3) return true;return false;};
        const rims=left && right && bridge && edge(12,22) && edge(77,86);
        const strands=[];
        for(let y=3;y<=14;y+=2) for(let x=32;x<=65;x+=3) {
            const p=color(x,y);
            if(p[3]>50 && light(p)<cheek*.76) strands.push(Array.from(p.slice(0,3)));
        }
        strands.sort((a,b)=>light(a)-light(b));
        return { glasses: !!rims, top: rims?(left[0]+right[0])/192:.33,
            bottom: rims?(left[1]+right[1])/192:.56, hair: strands.length>=9 ? strands[strands.length>>1] : null };
    }

    async function analyze(face) {
        const bytes=Uint8Array.from(atob(face.slice(face.indexOf(',')+1)), c=>c.charCodeAt(0));
        const bitmap=await createImageBitmap(new Blob([bytes],{type:'image/png'}));
        try {
            const canvas=new OffscreenCanvas(96,96), ctx=canvas.getContext('2d');
            ctx.drawImage(bitmap,0,0,96,96);
            return readFace(ctx.getImageData(0,0,96,96).data);
        } finally { bitmap.close(); }
    }

    // Oval acetate cross-section: the temple is wider vertically than it is
    // thick against the head. The upward edge follows the helix in bind pose.
    function temple(B, scene, side, hingeY, hingeZ) {
        const points = [
            [.069, hingeY, hingeZ], [.0698, hingeY, .145],
            [.072, 1.580, .104], [.075, 1.582, .063],
            [.076, 1.582, .046], [.0755, 1.581, .035],
            [.074, 1.577, .027], [.072, 1.567, .018],
            [.069, 1.557, .009], [.065, 1.551, .002]
        ].map(([x,y,z]) => new B.Vector3(side*x,y,z));
        const path = B.Curve3.CreateCatmullRomSpline(points, 5).getPoints();
        const rings = [];
        for (let j=0; j<12; j++) {
            const angle = j*Math.PI/6;
            rings.push([path[0], ...path.map((point,i) => {
                const t = i/(path.length-1);
                const tangent = path[Math.min(i+1,path.length-1)].subtract(path[Math.max(0,i-1)]);
                const normal = new B.Vector3(-tangent.z,0,tangent.x).normalize();
                const up = B.Vector3.Cross(normal,tangent.normalize()).normalize();
                const taper = Math.min(1,(1-t)*18+.18);
                return point.add(normal.scale(.00125*taper*Math.cos(angle)))
                    .add(up.scale((.0021+.0007*t)*taper*Math.sin(angle)));
            }), path[path.length-1]]);
        }
        return B.MeshBuilder.CreateRibbon('temple', {pathArray:rings,closeArray:true,
            sideOrientation:B.Mesh.DOUBLESIDE}, scene);
    }

    function bindToHead(B,mesh,skin) {
        mesh.parent=skin.parent;
        mesh.skeleton=skin.skeleton;
        const head=skin.skeleton.bones.find(b=>b.name==='head').getIndex();
        const n=mesh.getTotalVertices(), indices=new Float32Array(n*4), weights=new Float32Array(n*4);
        for(let i=0;i<n;i++){indices[4*i]=head;weights[4*i]=1;}
        mesh.setVerticesData(B.VertexBuffer.MatricesIndicesKind,indices);
        mesh.setVerticesData(B.VertexBuffer.MatricesWeightsKind,weights);
        mesh.isPickable=false;
    }

    // Concentric rings form a shallow convex optical surface inside the exact rim.
    // Indexed fans share normals across rings, letting the highlight travel with the view.
    function clearLenses(B, skin, outlines, center) {
        const mesh=new B.Mesh('cast-lenses', skin.getScene());
        const positions=[], indices=[];
        for (const rim of outlines) {
            const origin=positions.length/3, count=rim.length, firstIndex=indices.length;
            const cx=(rim[0][0]+rim[count/2][0])/2, cz=.169-.0035*(cx/.063)**2;
            positions.push(cx,center,cz+.0022);
            for(let ring=1;ring<=4;ring++) {
                const t=ring/4;
                for(let i=0;i<count;i++) {
                    const [x,y,z]=rim[i];
                    positions.push(cx+(x-cx)*t,center+(y-center)*t,cz+(z-cz)*t+.0022*(1-t*t));
                    const a=origin+1+(ring-1)*count+i, b=origin+1+(ring-1)*count+(i+1)%count;
                    if(ring===1) indices.push(origin,a,b);
                    else indices.push(a-count,a,b,b,b-count,a-count);
                }
            }
            // Babylon's clockwise front faces should point forward on both lenses.
            if(rim[0][0]>0) {
                for(let i=firstIndex;i<indices.length;i+=3) [indices[i+1],indices[i+2]]=[indices[i+2],indices[i+1]];
            }
        }
        const data=new B.VertexData(), normals=[];
        B.VertexData.ComputeNormals(positions,indices,normals);
        Object.assign(data,{positions,indices,normals});data.applyToMesh(mesh);
        bindToHead(B,mesh,skin);
        const glass=new B.StandardMaterial('cast-optical-glass',skin.getScene());
        glass.diffuseColor=new B.Color3(.42,.58,.65);
        glass.specularColor=new B.Color3(.94,.97,1);
        glass.specularPower=108;
        glass.useSpecularOverAlpha=true;
        glass.alpha=.055;
        glass.backFaceCulling=false;
        const fresnel=new B.FresnelParameters();
        fresnel.leftColor=new B.Color3(.16,.16,.16);
        fresnel.rightColor=new B.Color3(.012,.012,.012);
        fresnel.power=4;
        glass.opacityFresnelParameters=fresnel;
        if (skin.getScene().environmentTexture) {
            glass.reflectionTexture=skin.getScene().environmentTexture;
            glass.reflectionFresnelParameters=fresnel;
        }
        mesh.material=glass;
        mesh.onDisposeObservable.addOnce(()=>glass.dispose());
        return mesh;
    }

    function glasses(B,skin) {
        const scene=skin.getScene(), parts=[], lensPaths=[];
        const tube=(points,radius)=>parts.push(B.MeshBuilder.CreateTube('frame-part',{
            path:points.map(p=>new B.Vector3(...p)),radius,tessellation:8,cap:B.Mesh.CAP_ALL
        },scene));
        const center=1.574, height=.019;
        const front=(x,y)=>.169-.0035*(x/.063)**2+.075*(y-center);
        for(const side of [-1,1]) {
            const rim=[];
            for(let i=0;i<=48;i++) {
                const a=i*Math.PI/24, c=Math.cos(a), s=Math.sin(a);
                const x=side*(.0315+.0245*Math.sign(c)*Math.pow(Math.abs(c),.66));
                const y=center+height*Math.sign(s)*Math.pow(Math.abs(s),.68);
                rim.push([x,y,front(x,y)]);
            }
            tube(rim,.0017);
            lensPaths.push(rim.slice(0,-1));
            const [x,y,z]=rim[3];
            tube([[x,y,z],[side*.063,y+.0005,z-.0003],[side*.069,y,z-.002]],.0019);
            parts.push(temple(B,scene,side,y,z-.002));
        }
        const bridgeY=center+height*.34;
        tube([[-.008,bridgeY,front(.008,bridgeY)],[-.003,bridgeY+.002,.17],
            [0,bridgeY+.0025,.1705],[.003,bridgeY+.002,.17],[.008,bridgeY,front(.008,bridgeY)]],.0018);
        const frame=B.Mesh.MergeMeshes(parts,true);
        frame.name='cast-glasses';
        bindToHead(B,frame,skin);
        const material=new B.StandardMaterial('cast-acetate',scene);
        material.diffuseColor=B.Color3.FromInts(48,36,33);
        material.specularColor=new B.Color3(.48,.42,.38);
        material.specularPower=62;
        frame.isPickable=false;frame.material=material;
        const lenses=clearLenses(B,skin,lensPaths,center);
        frame.onDisposeObservable.addOnce(()=>{lenses.dispose();material.dispose();});
        return frame;
    }

    function sweep(B,source,color) {
        const mesh=source.clone('cast-swept-hair',source.parent,true);
        mesh.makeGeometryUnique();
        const pos=mesh.getVerticesData(B.VertexBuffer.PositionKind);
        const smooth=(lo,hi,v)=>{const t=Math.min(1,Math.max(0,(v-lo)/(hi-lo)));return t*t*(3-2*t);};
        for(let i=0;i<pos.length;i+=3) {
            const y=pos[i+1], z=pos[i+2];
            const crown=smooth(1.60,1.70,y), fringe=smooth(.065,.148,z)*smooth(1.54,1.61,y);
            // Balance the authored side part without shearing the crown sideways.
            // Reduce excess height above the scalp, keeping the temple roots fixed.
            pos[i]+=.004*crown;
            pos[i+1]-=.16*Math.max(0,y-1.60)*crown;
            pos[i+1]+=.004*fringe;
            pos[i+2]-=.003*fringe;
        }
        // Preserve the imported strand normals and the smoothing across UV seams.
        mesh.setVerticesData(B.VertexBuffer.PositionKind,pos);
        mesh.refreshBoundingInfo();
        const mat=source.material.clone('cast-portrait-hair',false);
        mat.albedoColor=B.Color3.FromInts(...color).toLinearSpace().scale(2.6);
        mesh.material=mat;mesh.isPickable=false;source.setEnabled(false);
        mesh.onDisposeObservable.addOnce(()=>mat.dispose());
        return mesh;
    }

    scope.updateCastHeadwear=function(B,rig,face,eyewear) {
        const surface=rig.castSurface;
        if(!surface || (surface.face===face && surface.eyewear===eyewear)) return;
        surface.face=face;surface.eyewear=eyewear;
        const revision=surface.revision=(surface.revision??0)+1;
        surface.frame?.dispose();surface.frame=null;
        surface.sweep?.dispose();surface.sweep=null;
        rig.castHair?.setEnabled(true);
        function apply(fit) {
            if(surface.revision!==revision || rig.root.isDisposed()) return;
            if(eyewear==='glasses' || (eyewear!=='none' && fit.glasses)) surface.frame=glasses(B,surface.skin);
            if(fit.hair && rig.castHair) surface.sweep=sweep(B,rig.castHair,fit.hair);
        }
        const fallback={top:.33,bottom:.56};
        if(face) analyze(face).then(apply,()=>apply(fallback)); else apply(fallback);
    };
    scope.castPortraitFeatures=readFace;
})(globalThis);
