// The close-up groom is a single skinned mesh of tapered ribbons.
// Positions are in the Innerscene head's bind space, in metres.
(function (scope) {
    'use strict';

    const COUNT = 9000, STEPS = 4, VERTICES = STEPS * 2 + 1;
    const TAU = Math.PI * 2;
    const FLEX = Float32Array.from({ length: VERTICES }, (_, vertex) => (Math.floor(vertex / 2) / STEPS) ** 2);
    const fraction = value => value - Math.floor(value);

    function guide(B, strand, t, bob) {
        const angle = strand.angle + strand.comb * t;
        const front = Math.max(0, Math.cos(angle));
        const spread = strand.elevation + strand.length * t;
        const edge = 1.89 - .85 * front ** 3;
        const latitude = Math.min(spread, edge);
        const hang = Math.max(0, spread - edge);
        return new B.Vector3(
            Math.sin(angle) * Math.sin(latitude) * (.081 + strand.layer),
            1.598 + Math.cos(latitude) * (.093 + strand.layer) - hang * (bob ? .021 + .094 * (1 - front ** 3) : .021),
            .052 + Math.cos(angle) * Math.sin(latitude) * (.096 + strand.layer + .027 * front)
        );
    }

    // A matte inner volume integrates fibers thinner than a pixel over the scalp.
    // The outer rows fade under the strand roots instead of ending at a hard rim.
    function innerVolume(B, scene, bind, bob, dry) {
        const rings = [], colors = [], samples = 96, lastRing = 24;
        for (let ring = 0; ring <= lastRing; ring++) {
            const height = ring / lastRing;
            const points = [];
            for (let sample = 0; sample <= samples; sample++) {
                const angle = sample * TAU / samples, front = Math.max(0, Math.cos(angle));
                const edge = 1.89 - .85 * front ** 3;
                const curl = Math.sin(angle * 5 + .7) * .030 + Math.sin(angle * 13) * .019;
                const bottom = edge + .018 + curl + (bob ? .50 * (1 - front ** 3) : 0);
                const spread = .012 + height * bottom;
                points.push(guide(B, { angle, comb: 0, elevation: spread, length: 0, layer: -.003 }, 0, bob));
                const shade = .96 + .034 * Math.cos(21 * angle - 6 * height + .7 * Math.sin(9 * angle));
                const coverage = Math.min(1, (1 - height) / .16);
                colors.push(shade, shade, shade, coverage * coverage * (3 - 2 * coverage));
            }
            rings.push(points);
        }
        const mesh = B.MeshBuilder.CreateRibbon('cast-hair-volume', {
            pathArray: rings,
            sideOrientation: B.Mesh.DOUBLESIDE
        }, scene);
        // RibbonBuilder duplicates the vertices for the back side.
        mesh.setVerticesData(B.VertexBuffer.ColorKind, Float32Array.from([...colors, ...colors]));
        mesh.hasVertexAlpha = true;
        bind(mesh);
        mesh.numBoneInfluencers = 1;
        const material = new B.StandardMaterial('cast-hair-volume-matte', scene);
        material.diffuseColor.copyFrom(dry);
        material.specularColor.set(.085,.078,.072);
        material.specularPower = 42;
        material.transparencyMode = B.Material.MATERIAL_ALPHABLEND;
        mesh.material = material;
        mesh.onDisposeObservable.addOnce(() => material.dispose());
        return mesh;
    }

    function build(B, source, bind, bob) {
        const scene = source.getScene();
        const mesh = new B.Mesh('cast-hair-strands', scene);
        const vertexCount = COUNT * VERTICES;
        const positions = new Float32Array(vertexCount * 3);
        const normals = new Float32Array(positions.length);
        const colors = new Float32Array(vertexCount * 4);
        const indices = new Uint32Array(COUNT * (STEPS * 6 - 3));
        let index = 0;
        const fibers = [];
        for (let i = 0; i < COUNT; i++) {
            const a = fraction((i + .5) * .61803398875), b = (i + .5) / COUNT;
            const c = fraction((i + .5) * .754877666);
            const angle = a * TAU;
            const front = Math.max(0, Math.cos(angle));
            const edge = 1.89 - .85 * front ** 3;
            const strand = {
                angle, elevation: Math.acos(1 - b * (1 - Math.cos(edge - .12))),
                comb: (.36 + .6 * c) * Math.tanh(8 * Math.sin(angle - .27 + (c - .5) * .12)),
                layer: .0006 + .006 * c,
                length: (bob ? .65 + .75 * (1 - front ** 3) : .53) * (.68 + .57 * c)
            };
            const start = i * VERTICES;
            const shade = .88 + c * .21;
            const radius = .000045 + .000032 * c;
            const points = Array.from({ length: STEPS + 1 }, (_, step) => guide(B, strand, step / STEPS, bob));
            for (let step = 0; step <= STEPS; step++) {
                const t = step / STEPS, point = points[step];
                const tangent = points[Math.min(STEPS, step + 1)].subtract(points[Math.max(0, step - 1)]).normalize();
                const outward = new B.Vector3(point.x, (point.y - 1.598) * .75, point.z - .052).normalize();
                const side = B.Vector3.Cross(tangent, outward).normalize();
                const normal = B.Vector3.Cross(side, tangent).normalize();
                const row = start + step * 2;
                const width = radius * (1 - t * .72);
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
            fibers.push({ start, phase: c * TAU, flow: Math.sin(angle), length: bob ? 1 : .46 });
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
        const volume = innerVolume(B,scene,bind,bob,dry);
        const rest = positions, moved = rest.slice();
        const bounds = mesh.getBoundingInfo().boundingBox;
        mesh.setBoundingInfo(new B.BoundingInfo(bounds.minimum.subtract(new B.Vector3(.06,.06,.06)),
            bounds.maximum.add(new B.Vector3(.06,.06,.06))));
        mesh.onDisposeObservable.addOnce(() => {
            volume.dispose();
            material.dispose();
        });

        let damp = 0, leanX = 0, leanZ = 0;
        return { mesh, move(time, delta, windX, windZ, rain) {
            damp += (rain - damp) * (1 - Math.exp(-delta / (rain > damp ? 1.75 : 6)));
            const relax = 1 - Math.exp(-delta * (8 - damp * 3));
            leanX += (windX - leanX) * relax;
            leanZ += (windZ - leanZ) * relax;
            const gust = Math.min(1, Math.hypot(leanX, leanZ));
            for (const fiber of fibers) {
                const flutter = Math.sin(time * 6.5 + fiber.phase) * (.0011 + .004 * gust) * (1 - .78*damp);
                const bend = fiber.length * (1 - .5*damp);
                const dx = leanX * .027 * bend + flutter - fiber.flow * damp * .006;
                const dy = -damp * .013 * fiber.length;
                const dz = leanZ * .027 * bend + flutter * .34;
                for (let v = 2; v < VERTICES; v++) {
                    const i = (fiber.start + v) * 3, flex = FLEX[v];
                    moved[i] = rest[i] + flex * dx;
                    moved[i+1] = rest[i+1] + flex * dy;
                    moved[i+2] = rest[i+2] + flex * dz;
                }
            }
            material.diffuseColor.copyFrom(dry).scaleInPlace(1 - .22*damp);
            volume.material.diffuseColor.copyFrom(material.diffuseColor);
            volume.material.specularPower = 42 + 36*damp;
            material.specularColor.set(.18+.2*damp,.16+.2*damp,.14+.2*damp);
            material.specularPower = 48 + 60*damp;
            mesh.updateVerticesData(B.VertexBuffer.PositionKind,moved);
        } };
    }

    scope.createCastStrands = build;
})(globalThis);
