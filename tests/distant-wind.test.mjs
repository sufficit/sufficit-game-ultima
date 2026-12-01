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
            assert.equal(dimension, 4);
            this.instancedBuffers = {};
        }
    };
}

test('leaf tips follow local wind through arbitrary model yaw while trunks stay fixed', () => {
    const browser = {};
    runInNewContext(source, browser);
    const plugins = [];
    const renderer = {
        ShaderLanguage: { WGSL: 1 },
        MaterialPluginBase: class { constructor() { plugins.push(this); } },
        VertexBuffer: { PositionKind: 'position' },
        Vector4: class {
            constructor(x, y, z, w) { Object.assign(this, { x, y, z, w }); }
            set(x, y, z, w) { Object.assign(this, { x, y, z, w }); }
        },
        Vector3: class {
            constructor(x, y, z) { this.x = x; this.y = y; this.z = z; }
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
        FoliageWetness: () => .4,
        // Mirror of WorldCanopyBend (RulesSmoke WorldCanopyBendChecks).
        AdvanceCanopyBend(states, now, step, eyeX, eyeZ, detailRange) {
            const out = Array.from(states);
            for (let i = 0; i < out.length; i += 10) {
                const [east, north, yaw, x, z] = out.slice(i, i + 5);
                const elapsed = out[i + 9] ? Math.min(.30, now - out[i + 9]) : step;
                out[i + 9] = now;
                const response = 1 - Math.exp(-elapsed * 9), sin = Math.sin(yaw), cos = Math.cos(yaw);
                const speed = Math.hypot(east, north), drag = speed > 0 ? Math.tanh(speed / 5) / speed : 0;
                out[i + 5] += ((east * cos - north * sin) * drag - out[i + 5]) * response;
                out[i + 6] += ((east * sin + north * cos) * drag - out[i + 6]) * response;
                const t = Math.min(1, Math.max(0, (detailRange - Math.hypot(x - eyeX, z - eyeZ)) / (detailRange * .35)));
                out[i + 8] = t * t * (3 - 2 * t);
                if (out[i + 8]) out[i + 7] = (out[i + 7] + elapsed * (3 + Math.hypot(out[i + 5], out[i + 6]) * 8)) % (2 * Math.PI);
            }
            return out;
        }
    };
    const prototype = pine();
    const canopy = browser.UltimaCanopy.create(renderer, {}, terrain, 50);
    const camera = { globalPosition: { x: 0, z: 0 } };
    canopy.register(prototype);
    for (const instance of prototype.instances) {
        instance.instancedBuffers.gardenWindBend = prototype.instancedBuffers.gardenWindBend;
    }

    const world = (x, z, yaw) => [x * Math.cos(yaw) + z * Math.sin(yaw), z * Math.cos(yaw) - x * Math.sin(yaw)];
    const bends = instance => {
        const { x, y } = instance.instancedBuffers.gardenWindBend;
        return world(x, y, instance.rotation.y);
    };
    const advance = (start, rain) => {
        for (let i = 0; i < 30; i++) canopy.update(camera, rain, start + i * .05);
    };
    const [first, second] = prototype.instances;
    canopy.sampleWind(1000, .2);
    advance(1, 0);
    assert(bends(first)[0] > .6 && Math.abs(bends(first)[1]) < 1e-9);
    assert(bends(second)[1] > .3 && Math.abs(bends(second)[0]) < 1e-9);
    const phase = first.instancedBuffers.gardenWindBend.z;
    assert(phase > 0);
    assert.equal(first.instancedBuffers.gardenWindBend.w, 1);
    assert.equal(first.rotation.y, Math.PI / 2);
    assert.notEqual(first.instancedBuffers.gardenWindBend, second.instancedBuffers.gardenWindBend);

    vectors = [-4, 0, 0, -2];
    canopy.sampleWind(1002, .2);
    advance(3, .8);
    assert(bends(first)[0] < -.6 && bends(second)[1] < -.3);
    assert.notEqual(phase, first.instancedBuffers.gardenWindBend.z);
    camera.globalPosition.x = 500;
    advance(4.5, .8);
    assert.equal(first.instancedBuffers.gardenWindBend.w, 0);
    assert(bends(first)[0] < -.6);

    vectors = [0, 0, 0, 0];
    canopy.sampleWind(1004, 0);
    advance(6.1, .8);
    assert(Math.hypot(...bends(first)) < .001);
    assert.deepEqual(first.rotation, { x: 0, y: Math.PI / 2, z: 0 });
    assert.deepEqual(second.rotation, { x: 0, y: Math.PI / 3, z: 0 });
    assert.match(plugins[0].getCustomCode('vertex', 0).CUSTOM_VERTEX_UPDATE_POSITION, /positionUpdated \+= vec3/);
    assert.match(plugins[0].getCustomCode('vertex', 1).CUSTOM_VERTEX_UPDATE_POSITION, /vertexInputs.gardenWindBend/);
});
