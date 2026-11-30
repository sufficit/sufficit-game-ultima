import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const browser = {};
runInNewContext(readFileSync(new URL('../src/wwwroot/js/game-lawn.js', import.meta.url), 'utf8'), browser);
const { build } = browser.UltimaLawn;

test('overlapping lawn strips keep seeded 5–10 cm height and follow the terrain', () => {
    const source = {
        positions: [-.5, .4, -.5, .5, .4, -.5, 0, 1.4, .5], anchors: [0, 0, 0],
        uvs: [0, 0, 1, 0, .5, 1],
        indices: [0, 1, 2], scale: [1.55, 1, 1.05], center: [0, 0, 0]
    };
    const groundAt = (x, z) => x * x * .15 + z * z * .25;
    const samples = [0, -.035, 0, .17, 0, .7, .75, groundAt(.75, 0) - .035, 0, .46, Math.PI, 1];
    const tile = build(source, samples, groundAt);
    assert.deepEqual(Array.from(tile.indices), [0, 1, 2, 3, 4, 5]);
    assert.equal(tile.uvs[10], .5);
    for (let i = 0; i < tile.roots.length; i += 3) {
        assert(Math.abs(tile.roots[i + 1] - groundAt(tile.roots[i], tile.roots[i + 2]) + .012) < 1e-7);
    }
    assert(Math.abs(tile.positions[7] - tile.roots[7] - .05) < 1e-7);
    assert(Math.abs(tile.positions[16] - tile.roots[16] - .10) < 1e-7);
    assert(Math.abs(tile.positions[3] - tile.roots[3]) <= .141);
    assert.equal(tile.positions[1], tile.roots[1]);
    assert.equal(tile.positions[10], tile.roots[10]);
    assert(tile.colors.every(Number.isFinite));
});

test('the pinned atlas keeps leaf blades and tightens them around their roots', () => {
    const buffers = {
        position: new Float32Array([0, 0, 0, 1, 1, 1, 2, .9, 2, 0, 0, 0, 4, 4, 4, 5, 3, 5]),
        uv: new Float32Array([0, 0, .4, 0, .4, 1, 0, 0, .63, 0, .63, 1])
    };
    const texture = {};
    const mesh = {
        getVerticesData: kind => buffers[kind],
        getIndices: () => [0, 1, 2, 3, 4, 5],
        material: { albedoTexture: texture }
    };
    const lawn = browser.UltimaLawn.template({ VertexBuffer: { PositionKind: 'position', UVKind: 'uv' } }, mesh);
    assert.deepEqual(Array.from(lawn.indices), [0, 1, 2]);
    assert(Math.abs(lawn.positions[3] - .52) < 1e-7);
    assert.equal(lawn.positions[4], 1);
    assert.equal(lawn.scale[1], 1);
    assert.equal(lawn.texture, texture);
});
