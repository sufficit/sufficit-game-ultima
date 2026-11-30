import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const source = readFileSync(new URL('../src/wwwroot/js/game-canopy.js', import.meta.url), 'utf8');

function pine() {
    const material = { name: 'foliage', diffuseColor: { clone: () => ({ scaleToRef() {} }) } };
    material.clone = () => ({ ...material });
    const instance = (x, z, yaw) => ({
        position: { x, z },
        rotation: { x: 0, y: yaw, z: 0 },
        instancedBuffers: {},
        isEnabled: () => true,
        isDisposed: () => false,
        getBoundingInfo: () => ({ boundingSphere: { centerWorld: { x } } })
    });
    return {
        material,
        name: 'model-tree.pine-crown',
        instances: [instance(30, 0, Math.PI / 2), instance(35, -3, Math.PI / 3)],
        onDisposeObservable: { addOnce() {} },
        subMeshes: [{ indexStart: 0, indexCount: 3, getMaterial: () => material }],
        getVerticesData: () => [0, 0, 0, 0, 2, 0, 1, 2, 0],
        getIndices: () => [0, 1, 2],
        getBoundingInfo: () => ({ boundingBox: { extendSize: { y: 1 } } }),
        setVerticesData(attribute, values) {
            assert.equal(attribute, 'gardenWindFlex');
            assert.deepEqual(Array.from(values), [0, .25, .5]);
        },
        registerInstancedBuffer(attribute, dimension) {
            assert.equal(attribute, 'gardenWindBend');
            assert.equal(dimension, 2);
            this.instancedBuffers = {};
        }
    };
}

test('distant canopies and leaf flex follow each local wind through arbitrary model yaw', () => {
    const browser = {};
    runInNewContext(source, browser);
    const plugins = [];
    class Vector2 {
        constructor(x, y) { this.x = x; this.y = y; }
    }
    const renderer = {
        ShaderLanguage: { WGSL: 1 },
        MaterialPluginBase: class { constructor() { plugins.push(this); } },
        VertexBuffer: { PositionKind: 'position' },
        Vector2,
        Vector3: class {
            static DistanceSquared(a, b) { return (a.x - b.x) ** 2; }
        }
    };
    let vectors = [4, 0, 0, 2];
    const terrain = {
        BuildFoliage: () => [0, .25, .5, 0, 2, 0],
        SampleCanopyWind: positions => {
            assert.deepEqual(Array.from(positions), [30, 0, 35, -3]);
            return vectors;
        },
        FoliageWetness: () => .4
    };
    const prototype = pine();
    const canopy = browser.UltimaCanopy.create(renderer, {}, terrain);
    const camera = { globalPosition: { x: 0 } };
    canopy.register(prototype);
    for (const instance of prototype.instances) {
        instance.instancedBuffers.gardenWindBend = prototype.instancedBuffers.gardenWindBend;
    }

    const world = (x, z, yaw) => [x * Math.cos(yaw) + z * Math.sin(yaw), z * Math.cos(yaw) - x * Math.sin(yaw)];
    const bends = instance => {
        const { x, y } = instance.instancedBuffers.gardenWindBend;
        return world(x, y, instance.rotation.y);
    };
    const lean = instance => world(-instance.rotation.z, instance.rotation.x, instance.rotation.y);
    const advance = (start, rain) => {
        for (let i = 0; i < 30; i++) canopy.update(camera, rain, start + i * .05);
    };
    const [first, second] = prototype.instances;
    canopy.sampleWind(1000, .2);
    advance(1, 0);
    for (const measure of [bends, lean]) {
        assert(measure(first)[0] > .02 && Math.abs(measure(first)[1]) < 1e-9);
        assert(measure(second)[1] > .01 && Math.abs(measure(second)[0]) < 1e-9);
    }
    assert.equal(first.rotation.y, Math.PI / 2);
    assert.notEqual(first.instancedBuffers.gardenWindBend, second.instancedBuffers.gardenWindBend);

    vectors = [-4, 0, 0, -2];
    canopy.sampleWind(1002, .2);
    advance(3, .8);
    assert(bends(first)[0] < -.6 && bends(second)[1] < -.3);
    assert(lean(first)[0] < -.02 && lean(second)[1] < -.01);

    vectors = [0, 0, 0, 0];
    canopy.sampleWind(1004, 0);
    advance(5, .8);
    assert(Math.hypot(...bends(first)) < .001);
    assert(Math.hypot(...lean(first)) < .001);
    assert.match(plugins[0].getCustomCode('vertex', 0).CUSTOM_VERTEX_UPDATE_POSITION, /positionUpdated.xz/);
    assert.match(plugins[0].getCustomCode('vertex', 1).CUSTOM_VERTEX_UPDATE_POSITION, /vertexInputs.gardenWindBend/);
});
