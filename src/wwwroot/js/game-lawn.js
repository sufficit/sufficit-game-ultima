// Lawn strips for the grass streamer: the engine (TerrainLawnTemplate, TerrainLawn) prepares the authored strip and
// builds each tile; this file only reads the Babylon.js mesh data and unpacks the engine buffers.
(function (root) {
    'use strict';

    function template(B, mesh, terrain) {
        const source = mesh.getVerticesData(B.VertexBuffer.PositionKind);
        const atlas = mesh.getVerticesData(B.VertexBuffer.UVKind);
        const texture = mesh.material?.albedoTexture;
        if (!source?.length || !atlas || !texture) throw new Error('Incomplete lawn GLB');
        const id = terrain.RegisterLawnTemplate(Float64Array.from(source), Float64Array.from(atlas), Int32Array.from(mesh.getIndices()));
        return { id, texture, cutoff: mesh.material.alphaCutOff ?? .5 };
    }

    // [vertices, indices, index bytes] as uint32, then positions, normals, colours, roots and UVs as float32, then indices.
    function build(terrain, source, samples) {
        const bytes = terrain.BuildLawnTile(source.id, Float64Array.from(samples));
        const { buffer, byteOffset } = bytes.byteOffset % 4 ? bytes.slice() : bytes;
        const [vertices, count, indexBytes] = new Uint32Array(buffer, byteOffset, 3);
        let offset = byteOffset + 12;
        const floats = size => { const view = new Float32Array(buffer, offset, size); offset += size * 4; return view; };
        const positions = floats(vertices * 3), normals = floats(vertices * 3), colors = floats(vertices * 4);
        const roots = floats(vertices * 3), uvs = floats(vertices * 2);
        const indices = indexBytes === 4 ? new Uint32Array(buffer, offset, count) : new Uint16Array(buffer, offset, count);
        return { positions, roots, normals, colors, uvs, indices };
    }

    root.UltimaLawn = { template, build };
})(globalThis);
