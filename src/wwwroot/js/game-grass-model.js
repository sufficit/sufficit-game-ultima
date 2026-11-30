// Original procedural ribbon geometry, in world metres. A tile remains one draw.
(function (root) {
    'use strict';

    const fineStrip = [0, .33, .69, 1];
    const shortStrip = [0, .52, 1];
    const farStrip = [0, 1];
    const goldenAngle = 2.399963229728653;
    const clamps = {
        far: { leaves: 1, vertices: 3, indices: 3 },
        compact: { leaves: 3, vertices: 17, indices: 33 },
        full: { leaves: 5, vertices: 25, indices: 45 }
    };

    function random(seed, salt) {
        let bits = seed ^ Math.imul(salt, 0x9e3779b9);
        bits = Math.imul(bits ^ (bits >>> 16), 0x7feb352d);
        bits = Math.imul(bits ^ (bits >>> 15), 0x846ca68b);
        return ((bits ^ (bits >>> 16)) >>> 0) / 4294967296;
    }

    function build(samples, tier, groundAt) {
        const profile = clamps[tier];
        const clumps = samples.length / 6;
        const positions = new Float32Array(clumps * profile.vertices * 3);
        const normals = new Float32Array(positions.length);
        const colors = new Float32Array(clumps * profile.vertices * 4);
        const roots = new Float32Array(positions.length);
        const indices = new Uint16Array(clumps * profile.indices);
        let vertex = 0, index = 0;

        function leaf(x, y, z, length, yaw, spread, width, hue, shade, strip, dry) {
            if (groundAt) y = groundAt(x, z) - .012;
            const first = vertex;
            const rightX = Math.cos(yaw), rightZ = Math.sin(yaw);
            const forwardX = -rightZ, forwardZ = rightX;

            function point(fraction, side) {
                const at = vertex * 3;
                const edge = (tier === 'far' ? width : Math.min(width, .009)) * (1 - fraction * .82) * side;
                const horizontal = Math.min(length, .12) * spread * fraction * fraction;
                positions[at] = x + forwardX * horizontal + rightX * edge;
                positions[at + 1] = y + Math.min(length, .10) * fraction * (1 - spread * fraction * fraction * .18);
                positions[at + 2] = z + forwardZ * horizontal + rightZ * edge;
                // Smooth upward-facing normals retain illumination on very narrow ribbons.
                const normalRise = .91 + fraction * .32;
                const tilt = .43 - fraction * .15;
                const norm = Math.hypot(normalRise, tilt);
                normals[at] = -forwardX * tilt / norm;
                normals[at + 1] = normalRise / norm;
                normals[at + 2] = -forwardZ * tilt / norm;
                roots[at] = x;
                roots[at + 1] = y;
                roots[at + 2] = z;
                const tint = shade * (.72 + fraction * .28);
                const color = vertex * 4;
                colors[color] = (.34 + hue * .06 + .04 * fraction + .07 * dry) * tint;
                colors[color + 1] = (.45 + hue * .08 + .06 * fraction - .03 * dry) * tint;
                colors[color + 2] = (.18 + (1 - hue) * .06 + .02 * fraction) * tint;
                colors[color + 3] = 1;
                vertex++;
            }

            for (let j = 0; j < strip.length - 1; j++) {
                point(strip[j], -1);
                point(strip[j], 1);
            }
            point(1, 0);
            for (let j = 0; j < strip.length - 2; j++) {
                const row = first + j * 2;
                indices.set([row, row + 1, row + 2, row + 1, row + 3, row + 2], index);
                index += 6;
            }
            indices.set([vertex - 3, vertex - 2, vertex - 1], index);
            index += 3;
        }

        for (let i = 0; i < samples.length; i += 6) {
            const x = samples[i], y = samples[i + 1], z = samples[i + 2];
            const height = samples[i + 3], yaw = samples[i + 4], shade = samples[i + 5];
            const seed = Math.imul(Math.round(x * 4096), 4181) ^ Math.imul(Math.round(z * 4096), 7283);
            const tint = random(seed, 1);
            if (tier === 'far') {
                leaf(x, y + .025, z, height * .72, yaw, .35, height * .47, tint, shade, farStrip, 0);
                continue;
            }
            for (let j = 0; j < profile.leaves; j++) {
                const azimuth = yaw + goldenAngle * j + (random(seed, j + 7) - .5) * .7;
                const start = j === 0 ? 0 : .036 + random(seed, j + 12) * .10;
                const length = height * (.49 + .46 * random(seed, j + 19));
                const spread = .31 + .79 * random(seed, j + 31);
                const dry = j > 1 && random(seed, j + 42) > .91 ? 1 : 0;
                const strip = j === 0 ? fineStrip : j === 4 ? farStrip : shortStrip;
                leaf(x - Math.sin(azimuth) * start, y + .025, z + Math.cos(azimuth) * start,
                    length, azimuth, spread, length * (.051 + random(seed, j + 51) * .034), tint,
                    shade * (.88 + random(seed, j + 63) * .16), strip, dry);
            }
        }
        return {
            positions: positions.subarray(0, vertex * 3),
            normals: normals.subarray(0, vertex * 3),
            colors: colors.subarray(0, vertex * 4),
            roots: roots.subarray(0, vertex * 3),
            indices: indices.subarray(0, index)
        };
    }

    root.UltimaGrassModel = { build };
})(globalThis);
