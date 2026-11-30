// Adapt the authored strip to a low lawn in world metres, one mesh per tile.
(function (root) {
    'use strict';

    function template(B, mesh) {
        const source = mesh.getVerticesData(B.VertexBuffer.PositionKind);
        const atlas = mesh.getVerticesData(B.VertexBuffer.UVKind);
        const texture = mesh.material?.albedoTexture;
        if (!source?.length || !atlas || !texture) throw new Error('Incomplete lawn GLB');
        const positions = [], uvs = [], indices = [], remap = new Map(), seams = new Map();
        const parents = [];
        const minimum = [Infinity, Infinity, Infinity], maximum = [-Infinity, -Infinity, -Infinity];
        const triangles = mesh.getIndices();
        for (let t = 0; t < triangles.length; t += 3) {
            const corners = [triangles[t], triangles[t + 1], triangles[t + 2]];
            // The first eight columns of the pinned LOD2 atlas contain the bright leaf blades.
            if (corners.some(i => atlas[i * 2] > .405)) continue;
            for (const i of corners) {
                if (!remap.has(i)) {
                    remap.set(i, positions.length / 3);
                    const vertex = positions.length / 3;
                    const key = source.slice(i * 3, i * 3 + 3).join(':');
                    parents.push(seams.get(key) ?? vertex);
                    if (!seams.has(key)) seams.set(key, vertex);
                    for (let axis = 0; axis < 3; axis++) {
                        const value = source[i * 3 + axis];
                        positions.push(value);
                        minimum[axis] = Math.min(minimum[axis], value);
                        maximum[axis] = Math.max(maximum[axis], value);
                    }
                    uvs.push(atlas[i * 2], atlas[i * 2 + 1]);
                }
                indices.push(remap.get(i));
            }
            const parent = rootOf(parents, indices.at(-3));
            parents[rootOf(parents, indices.at(-2))] = parent;
            parents[rootOf(parents, indices.at(-1))] = parent;
        }
        if (!indices.length) throw new Error('Lawn atlas has no leaf blades');
        shortenLeafReach(positions, parents);
        const scale = [1.55, 1, 1.05].map((size, axis) => size / (maximum[axis] - minimum[axis]));
        const center = [(minimum[0] + maximum[0]) / 2, minimum[1], (minimum[2] + maximum[2]) / 2];
        const cutoff = mesh.material.alphaCutOff ?? .5;
        return { positions, uvs, indices, texture, scale, center, cutoff };
    }

    function rootOf(parents, vertex) {
        while (parents[vertex] !== vertex) {
            parents[vertex] = parents[parents[vertex]];
            vertex = parents[vertex];
        }
        return vertex;
    }

    function shortenLeafReach(positions, parents) {
        const bases = new Map();
        for (let i = 0; i < parents.length; i++) {
            const group = rootOf(parents, i), at = i * 3;
            if (!bases.has(group) || positions[at + 1] < positions[bases.get(group) + 1]) bases.set(group, at);
        }
        // Tighten each blade around its base while retaining the strip's root distribution.
        for (let i = 0; i < parents.length; i++) {
            const base = bases.get(rootOf(parents, i)), at = i * 3;
            positions[at] = positions[base] + (positions[at] - positions[base]) * .52;
            positions[at + 2] = positions[base + 2] + (positions[at + 2] - positions[base + 2]) * .52;
        }
    }

    function build(source, samples, groundAt) {
        const count = samples.length / 6, vertexCount = source.positions.length / 3;
        const positions = new Float32Array(count * vertexCount * 3);
        const roots = new Float32Array(positions.length);
        const normals = new Float32Array(positions.length);
        const uvs = new Float32Array(count * vertexCount * 2);
        const colors = new Float32Array(count * vertexCount * 4).fill(1);
        const indices = count * vertexCount <= 65535 ? new Uint16Array(count * source.indices.length)
            : new Uint32Array(count * source.indices.length);
        const [scaleX, scaleY, scaleZ] = source.scale;
        const [centerX, baseY, centerZ] = source.center;
        for (let p = 0; p < count; p++) {
            const at = p * 6;
            const x = samples[at], y = samples[at + 1] + .035, z = samples[at + 2];
            const shade = .84 + samples[at + 5] * .16;
            const yaw = samples[at + 4];
            const sin = Math.sin(yaw), cos = Math.cos(yaw);
            // The seeded shade sample is uniform in [0.7, 1], independent of yaw.
            const height = .05 + .05 * Math.min(1, Math.max(0, (samples[at + 5] - .7) / .3));
            const slopeX = (groundAt(x + .5, z) - y) * 2;
            const slopeZ = (groundAt(x, z + .5) - y) * 2;
            // A shared terrain normal lights the densely layered canopy without dark backsides.
            const length = Math.hypot(slopeX, 1, slopeZ);
            for (let i = 0; i < vertexCount; i++) {
                const j = i * 3, k = (p * vertexCount + i) * 3;
                const east = (source.positions[j] - centerX) * scaleX;
                const north = (source.positions[j + 2] - centerZ) * scaleZ;
                const dx = east * cos + north * sin, dz = north * cos - east * sin;
                const floor = y + slopeX * dx + slopeZ * dz;
                const rise = Math.max(0, source.positions[j + 1] - baseY) * scaleY * height;
                positions[k] = roots[k] = x + dx;
                positions[k + 1] = floor + rise;
                positions[k + 2] = roots[k + 2] = z + dz;
                roots[k + 1] = floor;
                normals[k] = -slopeX / length;
                normals[k + 1] = 1 / length;
                normals[k + 2] = -slopeZ / length;
                colors.fill(shade, (p * vertexCount + i) * 4, (p * vertexCount + i) * 4 + 3);
            }
            uvs.set(source.uvs, p * vertexCount * 2);
            for (let i = 0; i < source.indices.length; i++) {
                indices[p * source.indices.length + i] = p * vertexCount + source.indices[i];
            }
        }
        return { positions, roots, normals, colors, uvs, indices };
    }

    root.UltimaLawn = { template, build };
})(globalThis);
