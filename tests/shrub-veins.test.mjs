import assert from 'node:assert/strict';
import { createHash } from 'node:crypto';
import { readFileSync } from 'node:fs';
import test from 'node:test';

const read = (path) => readFileSync(new URL('../' + path, import.meta.url));

// A stale hash would silently leave the shrub without veins.
test('the Graphics scene accepts the published shrub vein atlas', () => {
    const source = read('engine/Ultima.Terrain/Graphics/GraphicsGameScene.Shrubs.cs').toString();
    const file = /ShrubVeins = "([^"]+)"/.exec(source)[1];
    const atlas = read(file);
    assert.equal(createHash('sha256').update(atlas).digest('hex'), /ShrubVeinsHash = "([0-9a-f]{64})"/.exec(source)[1]);
    assert.equal(atlas.toString('latin1', 8, 12), 'WEBP');
});
