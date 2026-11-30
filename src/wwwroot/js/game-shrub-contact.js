// Track body contact in shrub-local metres. The shared prototype never moves.
(function (root) {
    'use strict';

    function create(B, prototype) {
        prototype.registerInstancedBuffer('gardenShrubContact', 4);
        prototype.instancedBuffers.gardenShrubContact = new B.Vector4(0, 0, 0, 0);
        const extents = prototype.getBoundingInfo().boundingBox.extendSize;
        const states = new WeakMap();
        return (actors, dt) => {
            const positions = Array.from(actors, actor => actor.isEnabled() ? actor.position : null).filter(Boolean);
            for (const shrub of prototype.instances) {
                if (shrub.isDisposed() || !shrub.isEnabled()) continue;
                const { x, y, z } = shrub.position;
                const contactRadius = Math.max(extents.x * shrub.scaling.x, extents.z * shrub.scaling.z) + .26;
                const top = y + extents.y * 2 * shrub.scaling.y;
                let nearest, distance = contactRadius;
                for (const actor of positions) {
                    if (actor.y > top + .12 || actor.y + 1.25 < y) continue;
                    const d = Math.hypot(actor.x - x, actor.z - z);
                    if (d < distance) { distance = d; nearest = actor; }
                }
                let state = states.get(shrub);
                if (!state && !nearest) continue;
                if (!state) {
                    const buffer = new B.Vector4(0, 0, 0, (x * 2.36 + z * 7.05) % (2 * Math.PI));
                    state = { buffer, touching: false };
                    states.set(shrub, state);
                    shrub.instancedBuffers.gardenShrubContact = buffer;
                }
                const { buffer } = state;
                const blend = 1 - Math.exp(-dt * (nearest ? 18 : 3.6));
                const pressure = nearest ? Math.min(1, (contactRadius - distance) / .29) : 0;
                if (nearest) {
                    const sin = Math.sin(shrub.rotation.y), cos = Math.cos(shrub.rotation.y);
                    const dx = nearest.x - x, dz = nearest.z - z;
                    const localX = (dx * cos - dz * sin) / shrub.scaling.x;
                    const localZ = (dx * sin + dz * cos) / shrub.scaling.z;
                    if (!state.touching && buffer.z < .12) {
                        buffer.x = localX;
                        buffer.y = localZ;
                        buffer.w = (buffer.w + 2.399963) % (2 * Math.PI);
                    } else {
                        buffer.x += (localX - buffer.x) * blend;
                        buffer.y += (localZ - buffer.y) * blend;
                    }
                }
                state.touching = !!nearest;
                buffer.z += (pressure - buffer.z) * blend;
                if (!nearest && buffer.z < .002) buffer.z = 0;
            }
        };
    }

    function deform(wgsl) {
        const value = (type, name, expression) => wgsl ? `let ${name} = ${expression};` : `${type} ${name} = ${expression};`;
        const contact = wgsl ? 'vertexInputs.gardenShrubContact' : 'gardenShrubContact';
        const vec3 = wgsl ? 'vec3f' : 'vec3';
        return `
            if (${contact}.z > 0.0) {
                ${value('vec2', 'away', `positionUpdated.xz - ${contact}.xy + positionUpdated.xz * 0.025`)}
                ${value('float', 'distanceToBody', 'length(away)')}
                ${value('float', 'branchFlex', 'smoothstep(0.055, 0.49, positionUpdated.y)')}
                ${value('float', 'touch', `${contact}.z * (1.0 - smoothstep(0.12, 0.57, distanceToBody)) * branchFlex`)}
                ${value('float', 'branchAngle', wgsl ? 'atan2(positionUpdated.z, positionUpdated.x + 0.0001)' : 'atan(positionUpdated.z, positionUpdated.x + 0.0001)')}
                ${value('float', 'crush', `smoothstep(0.10, 0.76, sin(branchAngle * 5.0 + ${contact}.w))`)}
                ${value('vec2', 'spread', 'away / max(distanceToBody, 0.04) * touch * (0.18 + 0.06 * crush)')}
                positionUpdated += ${vec3}(spread.x, -positionUpdated.y * touch * (0.045 + 0.25 * crush), spread.y);
            }`;
    }

    root.UltimaShrubContact = { create, deform };
})(globalThis);
