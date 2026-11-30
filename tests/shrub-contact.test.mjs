import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const browser = {};
runInNewContext(readFileSync(new URL('../src/wwwroot/js/game-shrub-contact.js', import.meta.url), 'utf8'), browser);
const { create } = browser.UltimaShrubContact;

test('nearby bodies press one shrub and release it without translating its base', () => {
    class Vector4 {
        constructor(x, y, z, w) { Object.assign(this, { x, y, z, w }); }
    }
    const shrub = (x, z) => ({
        position: { x, y: 0, z }, scaling: { x: 1, y: 1, z: 1 }, rotation: { y: Math.PI / 2 },
        isEnabled: () => true, isDisposed: () => false, instancedBuffers: {}
    });
    const near = shrub(1, 2), far = shrub(5, 5);
    const prototype = {
        instances: [near, far], instancedBuffers: {}, registerInstancedBuffer() {},
        getBoundingInfo: () => ({ boundingBox: { extendSize: { x: .4, y: .45, z: .4 } } })
    };
    const update = create({ Vector4 }, prototype);
    const actor = { position: { x: 1.2, y: 0, z: 2 }, isEnabled: () => true };
    for (let t = 0; t < 6; t++) update([actor], 1 / 30);
    const pressure = near.instancedBuffers.gardenShrubContact;
    assert(pressure.z > .9);
    assert(Math.abs(pressure.y - .2) < 1e-6);
    assert.equal(far.instancedBuffers.gardenShrubContact, undefined);
    assert.deepEqual(near.position, { x: 1, y: 0, z: 2 });

    const firstPass = pressure.w;
    actor.position.y = 2;
    update([actor], 1 / 30);
    assert(pressure.z > 0 && pressure.z < .95);
    for (let t = 0; t < 60; t++) update([actor], 1 / 30);
    assert.equal(pressure.z, 0);
    actor.position.y = 0;
    update([actor], 1 / 30);
    assert(pressure.z > 0);
    assert.notEqual(pressure.w, firstPass);
});

test('triangles of a leaf share their stem attachment while stem vertices keep individual anchors', () => {
    const positions = [0, .4, 0, .1, .4, 0, .2, .45, 0, .2, .5, 0,
        .05, .4, 0, .05, .2, 0, .06, .2, 0];
    const uv = [.01, .55, .24, .55, .24, .15, .01, .15, 0, .10, .2, .11, .2, .08];
    const anchors = browser.UltimaShrubContact.leafAnchors(positions, uv, [0, 1, 2, 0, 2, 3, 4, 5, 6]);
    const base = [...new Float32Array([.05, .4, 0])];
    for (let i = 0; i < 12; i += 3) assert.deepEqual([...anchors.slice(i, i + 3)], base);
    assert.deepEqual([...anchors.slice(12)], [...new Float32Array(positions.slice(12))]);
});
