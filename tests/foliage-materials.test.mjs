import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import test from 'node:test';

for (const [asset, materialName] of [['flora.pine', 'Leaves_Pine'], ['flora.fern', 'Leaves']]) {
    test(`${asset} renders the foliage planes from both sides`, async () => {
        const glb = await readFile(new URL(`../assets/glb/${asset}.glb`, import.meta.url));
        const jsonLength = glb.readUInt32LE(12);
        assert.equal(glb.toString('ascii', 16, 20), 'JSON');
        const { materials } = JSON.parse(glb.toString('utf8', 20, 20 + jsonLength));
        const foliage = materials.find(material => material.name === materialName);
        assert.equal(foliage?.doubleSided, true);
    });
}
