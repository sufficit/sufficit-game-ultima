import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const browser = {};
runInNewContext(readFileSync(new URL('../src/wwwroot/js/game-grass-model.js', import.meta.url), 'utf8'), browser);
const { build } = browser.UltimaGrassModel;
const sample = [8.2, .1, -3.7, .38, .6, .9];

test('grass clumps use deterministic, rooted leaves at three geometry budgets', () => {
    for (const [tier, vertices, triangles] of [['far', 3, 1], ['compact', 17, 11], ['full', 25, 15]]) {
        const geometry = build(sample, tier);
        assert.equal(geometry.positions.length / 3, vertices);
        assert.equal(geometry.indices.length / 3, triangles);
        assert.equal(geometry.roots.length, geometry.positions.length);
        assert.equal(geometry.colors.length / 4, vertices);
        assert.deepEqual(geometry, build(sample, tier));
        assert(geometry.indices.every(index => index < vertices));
        for (let i = 0; i < geometry.normals.length; i += 3) {
            assert(Math.abs(Math.hypot(...geometry.normals.subarray(i, i + 3)) - 1) < 1e-6);
        }
        assert(geometry.positions.every(Number.isFinite));
    }

    const full = build(sample, 'full');
    const rootPositions = new Set();
    for (let i = 0; i < full.roots.length; i += 3) rootPositions.add(full.roots.subarray(i, i + 3).join(','));
    assert.equal(rootPositions.size, 5);
    assert(full.positions[19] > full.roots[19]);
    assert.notEqual(full.positions[18], full.roots[18]);
});

test('a maximum density tile stays within a 16-bit index buffer', () => {
    const samples = Array.from({ length: 24 * 24 }, (_, i) => [i % 24, 0, Math.floor(i / 24), .3, 1, .8]).flat();
    const geometry = build(samples, 'full');
    assert.equal(geometry.positions.length / 3, 14_400);
    assert(geometry.indices.every(index => index < 14_400));
    assert.equal(geometry.indices.at(-1), 14_399);
});

test('individual ribbon roots follow the visible surface over uneven ground', () => {
    const groundAt = (x, z) => .1 * Math.sin(x * 15) - .3 * z;
    const tile = build(sample, 'full', groundAt);
    for (let i = 0; i < tile.roots.length; i += 3) {
        assert(Math.abs(tile.roots[i + 1] - groundAt(tile.roots[i], tile.roots[i + 2]) + .012) < 1e-6);
        assert(Math.hypot(tile.positions[i] - tile.roots[i], tile.positions[i + 2] - tile.roots[i + 2]) < .15);
    }
});
