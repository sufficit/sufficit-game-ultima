// Track body contact in shrub-local metres. The shared prototype never moves.
(function (root) {
    'use strict';

    // The engine (WorldShrubContact) finds each leaf's stem attachment.
    function leafAnchors(terrain, positions, uvs, triangles) {
        if (!uvs) return Float32Array.from(positions);
        return Float32Array.from(terrain.ShrubLeafAnchors(Float64Array.from(positions), Float64Array.from(uvs), Int32Array.from(triangles)));
    }

    // The engine (WorldShrubContact) tracks the pressure per shrub; this only gathers positions and writes the buffers.
    function create(B, prototype, terrain) {
        prototype.registerInstancedBuffer('gardenShrubContact', 4);
        prototype.instancedBuffers.gardenShrubContact = new B.Vector4(0, 0, 0, 0);
        const extents = prototype.getBoundingInfo().boundingBox.extendSize;
        const contact = terrain.CreateShrubContact();
        const buffers = new WeakMap();
        return (actors, dt) => {
            const bodies = [];
            for (const actor of actors) if (actor.isEnabled()) bodies.push(actor.position.x, actor.position.y, actor.position.z);
            const shrubs = [], values = [];
            for (const shrub of prototype.instances) {
                if (shrub.isDisposed() || !shrub.isEnabled()) continue;
                shrubs.push(shrub);
                const { position: p, scaling: s } = shrub;
                values.push(shrub.uniqueId, p.x, p.y, p.z, shrub.rotation.y, s.x, s.y, s.z);
            }
            if (!shrubs.length) return;
            const states = terrain.UpdateShrubContacts(contact, Float64Array.from(bodies), Float64Array.from(values),
                extents.x, extents.y, extents.z, dt);
            for (let i = 0; i < states.length; i += 5) {
                const shrub = shrubs[states[i]];
                let buffer = buffers.get(shrub);
                if (!buffer) {
                    buffer = new B.Vector4(0, 0, 0, 0);
                    buffers.set(shrub, buffer);
                    shrub.instancedBuffers.gardenShrubContact = buffer;
                }
                buffer.set(states[i + 1], states[i + 2], states[i + 3], states[i + 4]);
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
