// The close-up groom is a single skinned mesh of tapered, crossed strands.
// Positions are in the Innerscene head's bind space, in metres.
(function (scope) {
    'use strict';

    const COUNT = 1200, STEPS = 6, VERTICES = STEPS * 4 + 1;
    const TAU = Math.PI * 2;
    const FLEX = Float32Array.from({ length: VERTICES }, (_, vertex) => (Math.floor(vertex / 4) / STEPS) ** 2);
    const clamp = (x, lo, hi) => Math.min(hi, Math.max(lo, x));
    const fraction = value => value - Math.floor(value);

    function guide(B, strand, t, bob) {
        const angle = strand.angle + strand.comb * t;
        const front = Math.max(0, Math.cos(angle));
        const spread = strand.elevation + strand.length * t;
        const edge = 1.89 - .85 * front ** 3;
        const latitude = Math.min(spread, edge);
        const hang = Math.max(0, spread - edge);
        return new B.Vector3(
            Math.sin(angle) * Math.sin(latitude) * (.076 + strand.layer),
            1.598 + Math.cos(latitude) * (.093 + strand.layer) - hang * (bob ? .115 : .021),
            .052 + Math.cos(angle) * Math.sin(latitude) * (.096 + strand.layer)
        );
    }

    function build(B, source, bind, bob) {
        const scene = source.getScene();
        const mesh = new B.Mesh('cast-hair-strands', scene);
        const positions = [], normals = [], indices = [], colors = [];
        const fibers = [];
        for (let i = 0; i < COUNT; i++) {
            const a = fraction((i + .5) * .61803398875), b = (i + .5) / COUNT;
            const c = fraction((i + .5) * .754877666);
            const angle = a * TAU;
            const front = Math.max(0, Math.cos(angle));
            const edge = 1.89 - .85 * front ** 3;
            const strand = {
                angle, elevation: Math.acos(1 - b * (1 - Math.cos(edge - .12))),
                comb: (.45 + .65 * c) * (Math.sin(angle - .3) > 0 ? 1 : -.5),
                layer: .001 + .005 * c,
                length: (bob ? .65 + .75 * (1 - front ** 3) : .53) * (.68 + .57 * c)
            };
            const start = positions.length / 3;
            const shade = .63 + c * .65;
            const radius = .00145 + .0007 * c;
            const points = Array.from({ length: STEPS + 1 }, (_, step) => guide(B, strand, step / STEPS, bob));
            for (let step = 0; step <= STEPS; step++) {
                const t = step / STEPS, point = points[step];
                const tangent = points[Math.min(STEPS, step + 1)].subtract(points[Math.max(0, step - 1)]).normalize();
                const outward = new B.Vector3(point.x, (point.y - 1.598) * .75, point.z - .052).normalize();
                const side = B.Vector3.Cross(tangent, outward).normalize();
                const normal = B.Vector3.Cross(side, tangent).normalize();
                const width = radius * (1 - t * .86);
                if (step === STEPS) {
                    positions.push(point.x, point.y, point.z);
                    normals.push(normal.x, normal.y, normal.z);
                    colors.push(shade, shade, shade, 1);
                    break;
                }
                for (const offset of [side, side.negate(), normal, normal.negate()]) {
                    const vertex = point.add(offset.scale(width));
                    positions.push(vertex.x, vertex.y, vertex.z);
                    normals.push(offset.x, offset.y, offset.z);
                    colors.push(shade, shade, shade, 1);
                }
                const row = start + step * 4, next = row + 4;
                for (let blade = 0; blade < 4; blade += 2) {
                    const l = row + blade, r = l + 1, n = next + blade;
                    if (step === STEPS - 1) indices.push(l, r, next);
                    else indices.push(l, r, n, r, n + 1, n);
                }
            }
            fibers.push({ start, phase: c * TAU, flow: Math.sin(angle), length: bob ? 1 : .46 });
        }
        const data = new B.VertexData();
        Object.assign(data, { positions, normals, indices, colors });
        data.applyToMesh(mesh, true);
        bind(mesh);
        const material = new B.StandardMaterial('cast-strand-fibre', scene);
        const dry = source.material.albedoColor.toGammaSpace().scale(.74);
        material.diffuseColor.copyFrom(dry);
        material.specularColor.set(.18,.16,.14);
        material.specularPower = 48;
        material.backFaceCulling = false;
        mesh.material = material;
        const rest = Float32Array.from(positions), moved = rest.slice();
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
                const bend = fiber.length * (1 - .5*damp);
                const dx = leanX * .027 * bend + flutter - fiber.flow * damp * .006;
                const dy = -damp * .013 * fiber.length;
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
