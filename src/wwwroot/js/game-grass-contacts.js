// Bridge shoe poses into the terrain simulation and share its pressure texture between materials.
(function (root) {
    'use strict';

    // These match GrassFootprints in the terrain assembly. UVs address world X/Z.
    const side = 128, cell = .16, span = side * cell;
    function create(B, scene, terrain, contact) {
        const texture = B.RawTexture.CreateRTexture(new Uint8Array(side * side), side, side, scene, false, false,
            B.Texture.BILINEAR_SAMPLINGMODE, B.Constants.TEXTURETYPE_UNSIGNED_BYTE);
        texture.name = 'garden-foot-pressure';
        texture.wrapU = texture.wrapV = B.Texture.CLAMP_ADDRESSMODE;
        const feet = new Float64Array(2 * 24 * 5);
        let previous = -Infinity, originX = 0, originZ = 0, active = false;
        return {
            update(player, rigs, time, wetness) {
                if (time - previous < .05) return;
                const x = player.position.x, z = player.position.z;
                originX = Math.floor(x / cell) - side / 2;
                originZ = Math.floor(z / cell) - side / 2;
                let count = 0;
                for (const [actor, rig] of rigs) {
                    if (count === feet.length || !actor.isEnabled() ||
                        Math.abs(actor.position.x - x) > span / 2 + .4 || Math.abs(actor.position.z - z) > span / 2 + .4) continue;
                    for (const { shoe } of rig.legs) {
                        const m = shoe.computeWorldMatrix(true).m;
                        // Find the lowest point on the transformed shoe ellipsoid.
                        const radius = shoe.getBoundingInfo().boundingBox.extendSize.x;
                        const down = Math.hypot(m[1], m[5], m[9]) || 1;
                        const scale = radius / down;
                        const heading = Math.hypot(m[8], m[10]);
                        feet[count++] = m[12] - (m[0] * m[1] + m[4] * m[5] + m[8] * m[9]) * scale;
                        feet[count++] = m[13] - down * radius;
                        feet[count++] = m[14] - (m[2] * m[1] + m[6] * m[5] + m[10] * m[9]) * scale;
                        feet[count++] = heading > .01 ? m[8] / heading : Math.sin(actor.rotation.y);
                        feet[count++] = heading > .01 ? m[10] / heading : Math.cos(actor.rotation.y);
                        contact?.(shoe, feet, count - 5, wetness);
                    }
                }
                const pixels = terrain.UpdateGrassFootprints(originX, originZ, Number.isFinite(previous) ? time - previous : 0,
                    wetness, feet.subarray(0, count));
                previous = time;
                const visible = pixels.some(value => value > 0);
                if (visible || active) texture.update(pixels);
                active = visible;
            },
            bind(buffer) {
                buffer.setTexture('lawnPressure', texture);
                buffer.updateFloat4('pressureArea', originX * cell, originZ * cell, 1 / span, Number(active));
            }
        };
    }

    const uniform = { name: 'pressureArea', size: 4, type: 'vec4' };
    function shader(wgsl) {
        if (wgsl) return `
            var lawnPressure: texture_2d<f32>;
            var lawnPressureSampler: sampler;
            fn lawnCompression(world: vec2f) -> f32 {
                let area = uniforms.pressureArea;
                let uv = (world - area.xy) * area.z;
                if (area.w == 0.0 || any(uv < vec2f(0.0)) || any(uv >= vec2f(1.0))) { return 0.0; }
                return textureSampleLevel(lawnPressure, lawnPressureSampler, uv, 0.0).r;
            }`;
        return `
            uniform sampler2D lawnPressure;
            float lawnCompression(vec2 world) {
                vec2 uv = (world - pressureArea.xy) * pressureArea.z;
                if (pressureArea.w == 0.0 || any(lessThan(uv, vec2(0.0))) || any(greaterThanEqual(uv, vec2(1.0)))) return 0.0;
                return texture2D(lawnPressure, uv).r;
            }`;
    }

    root.UltimaGrassContacts = { create, uniform, shader };
})(globalThis);
