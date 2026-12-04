// The close-up groom is a single skinned mesh of tapered ribbons.
// Positions are in the Innerscene head's bind space, in metres.
(function (scope) {
    'use strict';

    const COUNT = 100_000, STEPS = 4, VERTICES = STEPS * 2 + 1;
    const TAU = Math.PI * 2;
    const STATIONS = [0, .06, .39, .70, 1];
    const scalpTables = new WeakMap();
    const FLEX = Float32Array.from({ length: VERTICES }, (_, vertex) => STATIONS[Math.floor(vertex / 2)] ** 2);
    const fraction = value => value - Math.floor(value);

    function scalpCoordinates(x, y, z) {
        const u = x / .081, v = (z - .052) / .103;
        return [Math.atan2(u,v), Math.atan2(Math.hypot(u,v), (y - 1.598) / .093)];
    }

    function hairline(angle) {
        return 1.89 - .85 * Math.max(0, Math.cos(angle)) ** 3;
    }

    // Sample follicles by surface area on the actual bind-pose head triangles.
    // The hairline mask excludes the face and ears, including their skin folds.
    function scalpTable(B, skin) {
        const positions = skin.getVerticesData(B.VertexBuffer.PositionKind);
        const cached = scalpTables.get(positions);
        if (cached) return cached;
        const indices = skin.getIndices(), faces = [];
        let total = 0;
        for (let i = 0; i < indices.length; i += 3) {
            const a = indices[i] * 3, b = indices[i + 1] * 3, c = indices[i + 2] * 3;
            if (Math.min(positions[a+1],positions[b+1],positions[c+1]) < 1.53 ||
                Math.max(Math.abs(positions[a]),Math.abs(positions[b]),Math.abs(positions[c])) > .074) continue;
            const origin = B.Vector3.FromArray(positions,a);
            const u = B.Vector3.FromArray(positions,b).subtract(origin);
            const v = B.Vector3.FromArray(positions,c).subtract(origin);
            const center = origin.add(u.add(v).scale(1/3));
            const [angle, latitude] = scalpCoordinates(center.x,center.y,center.z);
            if (latitude > hairline(angle) - .035) continue;
            const cross = B.Vector3.Cross(u,v), area = cross.length() * .5;
            if (area < 1e-9) continue;
            const normal = cross.normalize();
            if (B.Vector3.Dot(normal,new B.Vector3(center.x,center.y-1.598,center.z-.052)) < 0) normal.negateInPlace();
            total += area;
            faces.push({origin,u,v,normal,limit:total});
        }
        const table = {faces,total};
        scalpTables.set(positions,table);
        return table;
    }

    function follicle(table, i) {
        const area = fraction((i + .5) * .61803398875) * table.total;
        let low = 0, high = table.faces.length - 1;
        while (low < high) {
            const mid = (low + high) >> 1;
            if (area < table.faces[mid].limit) high = mid;
            else low = mid + 1;
        }
        const face = table.faces[low];
        if (!face) return null;
        const r = Math.sqrt(fraction((i + .5) * .569840291));
        const s = fraction((i + .5) * .414213562);
        return {point:face.origin.add(face.u.scale(r * (1-s))).addInPlace(face.v.scale(r*s)), normal:face.normal};
    }

    function characterSeed(id) {
        let hash = 2166136261;
        for (const character of id) hash = Math.imul(hash ^ character.codePointAt(0), 16777619);
        return hash >>> 0;
    }

    function randomFrom(key) {
        key = Math.imul(key ^ (key >>> 16), 0x7feb352d);
        key = Math.imul(key ^ (key >>> 15), 0x846ca68b);
        return ((key ^ (key >>> 16)) >>> 0) / 0x100000000;
    }

    // The two samples give a triangular distribution around the character's
    // typical diameter. Keep the extreme variations inside 25–125 µm.
    function shaftDiameter(seed, strand, typical, fringe) {
        const key = seed ^ Math.imul(strand + 1, 0x9e3779b1);
        const variation = randomFrom(key) + randomFrom(key ^ 0x85ebca6b) - 1;
        const center = typical * (1 - .06 * fringe);
        const spread = Math.min(typical * .26, variation < 0 ? center - 25 : 125 - center);
        return (center + variation * spread) * 1e-6;
    }

    function guide(B, strand, t, bob) {
        const angle = strand.angle + strand.comb * t;
        const front = Math.max(0, Math.cos(angle));
        const spread = strand.elevation + strand.length * t;
        const edge = hairline(angle);
        const latitude = Math.min(spread, edge);
        const hang = Math.max(0, spread - edge);
        return new B.Vector3(
            Math.sin(angle) * Math.sin(latitude) * (.081 + strand.layer),
            1.598 + Math.cos(latitude) * (.093 + strand.layer) - hang * (bob ? .021 + .094 * (1 - front ** 3) : .021),
            .052 + Math.cos(angle) * Math.sin(latitude) * (.096 + strand.layer + .027 * front)
        );
    }

    function build(B, source, skin, bind, bob, id, preferredDiameter) {
        const scene = source.getScene();
        const table = scalpTable(B,skin);
        if (!table.faces.length) return null;
        const mesh = new B.Mesh('cast-hair-strands', scene);
        const vertexCount = COUNT * VERTICES;
        const positions = new Float32Array(vertexCount * 3);
        const normals = new Float32Array(positions.length);
        const colors = new Float32Array(vertexCount * 4);
        const indices = new Uint32Array(COUNT * (STEPS * 6 - 3));
        const seed = characterSeed(id);
        const typicalDiameter = preferredDiameter ?? (56 + 38 * randomFrom(seed));
        let index = 0;
        const fibers = [];
        for (let i = 0; i < COUNT; i++) {
            const root = follicle(table,i);
            const {point,normal:rootNormal} = root;
            const [angle,elevation] = scalpCoordinates(point.x,point.y,point.z);
            const front = Math.max(0, Math.cos(angle));
            const variation = fraction((i + .5) * .754877666);
            const lengthRank = fraction((i + .5) * .732050808);
            const fringe = Math.max(0, Math.min(1, 1 - (hairline(angle) - elevation) / .30));
            const newGrowth = lengthRank < .08;
            const lengthScale = newGrowth ? .10 + 3.2 * lengthRank : .46 + .86 * lengthRank;
            const diameter = shaftDiameter(seed,i,typicalDiameter,fringe);
            const strand = {
                angle, elevation,
                comb: (.34 + .47 * variation) * Math.tanh(8 * Math.sin(angle - .27 + (variation - .5) * .12)),
                layer: .0008 + .006 * variation,
                length: (bob ? .65 + .75 * (1 - front ** 3) : .53) * lengthScale
            };
            const start = i * VERTICES, shade = .88 + variation * .21;
            const offset = point.subtract(guide(B,strand,0,bob));
            const points = STATIONS.map(t => guide(B,strand,t,bob).addInPlace(offset.scale((1-t)**4)));
            points[0] = point.subtract(rootNormal.scale(.0007));
            // The buried root and the first exposed point cross the source
            // triangle along its normal, before the shaft turns into the groom.
            points[1] = point.add(rootNormal.scale(.00125));
            let length = 0;
            for (let step = 1; step <= STEPS; step++) length += B.Vector3.Distance(points[step-1],points[step]);
            for (let step = 0; step <= STEPS; step++) {
                const t = STATIONS[step], point = points[step];
                const tangent = points[Math.min(STEPS, step + 1)].subtract(points[Math.max(0, step - 1)]).normalize();
                const outward = new B.Vector3(point.x, (point.y - 1.598) * .75, point.z - .052).normalize();
                const side = B.Vector3.Cross(tangent, outward);
                if (side.lengthSquared() < 1e-10) side.copyFrom(B.Vector3.Cross(tangent, B.Axis.X));
                side.normalize();
                const normal = B.Vector3.Cross(side, tangent).normalize();
                const row = start + step * 2;
                const width = diameter * .5 * (1 - (newGrowth ? .60 : .20) * t ** 4);
                const count = step === STEPS ? 1 : 2;
                for (let sideIndex = 0; sideIndex < count; sideIndex++) {
                    const vertex = count === 1 ? point : point.add(side.scale(sideIndex ? -width : width));
                    const at = row + sideIndex;
                    vertex.toArray(positions, at * 3);
                    normal.toArray(normals, at * 3);
                    colors.set([shade,shade,shade,1], at * 4);
                }
                if (step === STEPS) continue;
                const next = row + 2;
                indices[index++] = row;
                indices[index++] = row + 1;
                indices[index++] = next;
                if (step < STEPS - 1) {
                    indices[index++] = row + 1;
                    indices[index++] = next + 1;
                    indices[index++] = next;
                }
            }
            const flexibility = Math.min(1.35, Math.max(.08, length / .12 * (.000075 / diameter) ** 1.3));
            fibers.push({ start, phase: variation * TAU, flow: Math.sin(angle), flexibility });
        }
        const data = new B.VertexData();
        Object.assign(data, { positions, normals, indices, colors });
        data.applyToMesh(mesh, true);
        bind(mesh);
        mesh.numBoneInfluencers = 1;
        const material = new B.StandardMaterial('cast-strand-fibre', scene);
        const dry = source.material.albedoColor.toGammaSpace().scale(.74);
        material.diffuseColor.copyFrom(dry);
        material.specularColor.set(.18,.16,.14);
        material.specularPower = 48;
        material.backFaceCulling = false;
        mesh.material = material;
        const rest = positions, moved = rest.slice();
        const bounds = mesh.getBoundingInfo().boundingBox;
        mesh.setBoundingInfo(new B.BoundingInfo(bounds.minimum.subtract(new B.Vector3(.06,.06,.06)),
            bounds.maximum.add(new B.Vector3(.06,.06,.06))));
        mesh.onDisposeObservable.addOnce(() => material.dispose());

        let damp = 0, leanX = 0, leanZ = 0;
        return { mesh, move(time, delta, windX, windZ, rain) {
            damp += (rain - damp) * (1 - Math.exp(-delta / (rain > damp ? 1.75 : 6)));
            const relax = 1 - Math.exp(-delta * (8 - damp * 3));
            leanX += (windX - leanX) * relax;
            leanZ += (windZ - leanZ) * relax;
            const gust = Math.min(1, Math.hypot(leanX, leanZ));
            for (const fiber of fibers) {
                const flutter = Math.sin(time * 6.5 + fiber.phase) * (.0011 + .004 * gust) * (1 - .78*damp);
                const bend = fiber.flexibility * (1 - .5*damp);
                const dx = leanX * .027 * bend + flutter - fiber.flow * damp * .006;
                const dy = -damp * .013 * fiber.flexibility;
                const dz = leanZ * .027 * bend + flutter * .34;
                for (let v = 4; v < VERTICES; v++) {
                    const i = (fiber.start + v) * 3, flex = FLEX[v];
                    moved[i] = rest[i] + flex * dx;
                    moved[i+1] = rest[i+1] + flex * dy;
                    moved[i+2] = rest[i+2] + flex * dz;
                }
            }
            material.diffuseColor.copyFrom(dry).scaleInPlace(1 - .22*damp);
            material.specularColor.set(.18+.2*damp,.16+.2*damp,.14+.2*damp);
            material.specularPower = 48 + 60*damp;
            mesh.updateVerticesData(B.VertexBuffer.PositionKind,moved);
        } };
    }

    scope.createCastStrands = build;
})(globalThis);
