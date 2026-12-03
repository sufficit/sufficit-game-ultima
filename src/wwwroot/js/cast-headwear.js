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

    function glasses(B,skin,fit) {
        const scene=skin.getScene(), parts=[];
        const tube=(points,radius)=>parts.push(B.MeshBuilder.CreateTube('frame-part',{
            path:points.map(p=>new B.Vector3(...p)),radius,tessellation:8,cap:B.Mesh.CAP_ALL
        },scene));
        const front=x=>.168-.035*Math.pow(Math.abs(x)/.059,1.7);
        const center=1.648-(fit.top+fit.bottom)*.199/2, height=(fit.bottom-fit.top)*.199/2;
        for(const side of [-1,1]) {
            const rim=[];
            for(let i=0;i<=40;i++) {
                const a=i*Math.PI/20, c=Math.cos(a), s=Math.sin(a);
                const x=side*(.028+.026*Math.sign(c)*Math.pow(Math.abs(c),.72));
                rim.push([x,center+height*Math.sign(s)*Math.pow(Math.abs(s),.78),front(x)]);
            }
            tube(rim,.0019);
            tube([[side*.054,center+.007,front(.054)],[side*.065,center+.007,.126],
                [side*.077,center+.005,.079],[side*.08,center+.003,.044],[side*.08,center-.003,.036],[side*.078,center-.012,.019]],.0018);
        }
        tube([[-.003,center+.006,.168],[0,center+.009,.17],[.003,center+.006,.168]],.0021);
        const frame=B.Mesh.MergeMeshes(parts,true);
        frame.name='cast-glasses';
        frame.parent=skin.parent;
        frame.skeleton=skin.skeleton;
        const head=skin.skeleton.bones.find(b=>b.name==='head').getIndex();
        const n=frame.getTotalVertices(), indices=new Float32Array(n*4), weights=new Float32Array(n*4);
        for(let i=0;i<n;i++){indices[4*i]=head;weights[4*i]=1;}
        frame.setVerticesData(B.VertexBuffer.MatricesIndicesKind,indices);
        frame.setVerticesData(B.VertexBuffer.MatricesWeightsKind,weights);
        const material=new B.StandardMaterial('cast-acetate',scene);
        material.diffuseColor=B.Color3.FromInts(48,36,33);
        material.specularColor=new B.Color3(.48,.42,.38);
        material.specularPower=62;
        frame.isPickable=false;frame.material=material;
        frame.onDisposeObservable.addOnce(()=>material.dispose());
        return frame;
    }

    function sweep(B,source,color) {
        const mesh=source.clone('cast-swept-hair',source.parent,true);
        mesh.makeGeometryUnique();
        const pos=mesh.getVerticesData(B.VertexBuffer.PositionKind);
        const smooth=(lo,hi,v)=>{const t=Math.min(1,Math.max(0,(v-lo)/(hi-lo)));return t*t*(3-2*t);};
        for(let i=0;i<pos.length;i+=3) {
            const x=pos[i], y=pos[i+1], z=pos[i+2];
            const crown=smooth(1.60,1.70,y), fringe=smooth(.065,.148,z)*smooth(1.54,1.61,y);
            const wave=Math.cos(139*x-25*z+13*(y-1.62));
            pos[i]+=.017*crown+.006*fringe;
            pos[i+1]+=crown*(.009+.008*Math.cos((x-.026)*35)) + fringe*(.020+.003*wave);
            pos[i+2]-=.013*fringe+.006*crown;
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
            if(eyewear==='glasses' || (eyewear!=='none' && fit.glasses)) surface.frame=glasses(B,surface.skin,fit);
            if(fit.hair && rig.castHair) surface.sweep=sweep(B,rig.castHair,fit.hair);
        }
        const fallback={top:.33,bottom:.56};
        if(face) analyze(face).then(apply,()=>apply(fallback)); else apply(fallback);
    };
    scope.castPortraitFeatures=readFace;
})(globalThis);
