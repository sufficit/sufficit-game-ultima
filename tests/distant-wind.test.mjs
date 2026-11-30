import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const source = readFileSync(new URL('../src/wwwroot/js/game-canopy.js', import.meta.url), 'utf8');

function mesh() {
    return {
        uploads: [],
        onDisposeObservable: { addOnce() {} },
        getVerticesData: () => [0, 0, 0, 0, 2, 0, 1, 2, 0],
        getIndices: () => [0, 1, 2],
        getBoundingInfo: () => ({ boundingBox: { extendSize: { y: 1 } } }),
        makeGeometryUnique() {},
        setVerticesData(_kind, positions) { this.initial = Array.from(positions); },
        updateVerticesData(_kind, positions) { this.uploads.push(Array.from(positions)); },
        addLODLevel(distance, far) { this.lod = { distance, far }; },
        clone: mesh
    };
}

test('wind moves distant canopy vertices without a nearby plant or extra rain contacts', () => {
    const browser = {};
    runInNewContext(source, browser);
    const renderer = {
        VertexBuffer: { PositionKind: 'position' },
        Vector3: class {
            static DistanceSquared(a, b) { return (a.x - b.x) ** 2; }
        }
    };
    const terrain = {
        BuildFoliage: () => [
            0, 0, 0, .3, 0, 0, .6, 0, 0,
            0, 0, 0, 0, .5, 0, 0, .6, 0,
            0, 2, 0
        ],
        SampleCanopyWind: positions => {
            assert.deepEqual(Array.from(positions), [30, 0, 35, -3]);
            return [4, 0, 0, 2];
        },
        FoliageWetness: () => .4
    };
    const pine = mesh();
    pine.name = 'model-tree.pine-crown';
    pine.subMeshes = [{ indexStart: 0, indexCount: 3, getMaterial: () => null }];
    const instance = (x, z) => ({
        position: { x, z },
        rotation: { x: 0, y: Math.PI / 2, z: 0 },
        isEnabled: () => true,
        isDisposed: () => false,
        getBoundingInfo: () => ({ boundingSphere: { centerWorld: { x } } })
    });
    pine.instances = [instance(30, 0), instance(35, -3)];
    const canopy = browser.UltimaCanopy.create(renderer, {}, terrain);
    const camera = { globalPosition: { x: 0 } };

    canopy.register(pine);
    assert.equal(pine.lod.distance, 14);
    canopy.sampleWind(1000, .2);
    canopy.update(camera, .2, 0, 1);
    canopy.update(camera, .2, 0, 1.04);
    canopy.update(camera, .2, .8, 1.08);
    assert.equal(pine.uploads.length, 0);
    const [first, second] = pine.instances;
    assert.ok(first.rotation.x > .02 && Math.abs(first.rotation.z) < 1e-8);
    assert.ok(second.rotation.z > .01 && Math.abs(second.rotation.x) < 1e-8);
    assert.equal(first.rotation.y, Math.PI / 2);

    const far = pine.lod.far;
    assert.equal(far.uploads.length, 2);
    assert.notDeepEqual(far.uploads[0], far.uploads[1]);
    assert.deepEqual(far.uploads[0].slice(0, 3), [0, 0, 0]);

    canopy.update(camera, 0, .8, 1.17);
    assert.deepEqual(far.uploads.at(-1), far.initial);
});
