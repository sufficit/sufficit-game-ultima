// Track body contact in shrub-local metres. The shared prototype never moves.
(function (root) {
    'use strict';

    function leafAnchors(positions, uvs, triangles) {
        const anchors = Float32Array.from(positions);
        if (!uvs) return anchors;
        const parents = Int32Array.from({ length: positions.length / 3 }, (_, i) => i);
        function find(i) {
            while (parents[i] !== i) {
                parents[i] = parents[parents[i]];
                i = parents[i];
            }
            return i;
        }
        const leaves = new Set();
        for (let i = 0; i < triangles.length; i += 3) {
            const a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
            // The pinned atlas reserves its first eighth for stems and berries.
            if (Math.min(uvs[a * 2 + 1], uvs[b * 2 + 1], uvs[c * 2 + 1]) < .125) continue;
            parents[find(b)] = find(a);
            parents[find(c)] = find(a);
            leaves.add(a).add(b).add(c);
        }
        const bases = new Map();
        for (const index of leaves) {
            const group = find(index), v = uvs[index * 2 + 1], offset = index * 3;
            let base = bases.get(group);
            // The bottom edge of the card meets the stem. Average its corners.
            if (!base || v > base.v) bases.set(group, base = { v, x: 0, y: 0, z: 0, count: 0 });
            if (v !== base.v) continue;
            base.x += positions[offset];
            base.y += positions[offset + 1];
            base.z += positions[offset + 2];
            base.count++;
        }
        for (const index of leaves) {
            const base = bases.get(find(index)), offset = index * 3;
            anchors[offset] = base.x / base.count;
            anchors[offset + 1] = base.y / base.count;
            anchors[offset + 2] = base.z / base.count;
        }
        return anchors;
    }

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
        const anchor = wgsl ? 'vertexInputs.gardenShrubAnchor' : 'gardenShrubAnchor';
        const vec2 = wgsl ? 'vec2f' : 'vec2';
        const vec3 = wgsl ? 'vec3f' : 'vec3';
        return `
            if (${contact}.z > 0.0) {
                ${value('vec2', 'away', `${anchor}.xz - ${contact}.xy`)}
                ${value('float', 'distanceToBody', 'length(away)')}
                ${value('float', 'branchFlex', `smoothstep(0.025, 0.30, ${anchor}.y)`)}
                ${value('float', 'touch', `${contact}.z * (1.0 - smoothstep(0.12, 0.57, distanceToBody)) * branchFlex`)}
                ${value('float', 'branchAngle', wgsl ? `atan2(${anchor}.z, ${anchor}.x + 0.0001)` : `atan(${anchor}.z, ${anchor}.x + 0.0001)`)}
                ${value('float', 'crush', `smoothstep(0.10, 0.76, sin(branchAngle * 5.0 + ${contact}.w))`)}
                ${value('vec2', 'direction', `away + (1.0 - smoothstep(0.0, 0.12, distanceToBody)) * 0.08 * ${vec2}(cos(branchAngle), sin(branchAngle))`)}
                ${value('vec2', 'spread', 'direction / max(length(direction), 0.06) * touch * (0.20 + 0.065 * crush)')}
                positionUpdated += ${vec3}(spread.x, -${anchor}.y * touch * (0.045 + 0.20 * crush), spread.y);
            }`;
    }

    root.UltimaShrubContact = { create, deform, leafAnchors };
})(globalThis);
