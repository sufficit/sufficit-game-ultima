import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { runInNewContext } from 'node:vm';
import test from 'node:test';

const source = await readFile(new URL('../src/wwwroot/js/game-placements.js', import.meta.url), 'utf8');

function createFixture() {
    const lights = [];
    const meshes = [];
    const avatars = [{ x: 0, z: 0 }];
    const vector = () => ({
        set(x, y, z) { Object.assign(this, { x, y, z }); },
        copyFrom(point) { Object.assign(this, point); }
    });
    function mesh() {
        const callbacks = [];
        return {
            position: vector(), scaling: vector(), rotation: {}, isEnabled: () => true,
            onDisposeObservable: { addOnce(callback) { callbacks.push(callback); } },
            dispose() { callbacks.forEach(callback => callback()); }
        };
    }

    const instancedMesh = () => ({
        ...mesh(),
        createInstance(name) {
            const instance = { ...mesh(), name };
            meshes.push(instance);
            return instance;
        }
    });
    const context = {
        BABYLON: {
            StandardMaterial: class {},
            Color3: class { static FromInts(...rgb) { return rgb; } },
            Vector3: { Zero: vector },
            MeshBuilder: { CreateBox: instancedMesh, CreateCylinder: mesh },
            Mesh: { MergeMeshes: instancedMesh },
            Light: { INTENSITYMODE_AUTOMATIC: 0, INTENSITYMODE_LUMINOUSPOWER: 1 },
            PointLight: class {
                position = vector();
                constructor(name) { this.name = name; lights.push(this); }
                isEnabled() { return this.enabled === true; }
                setEnabled(value) { this.enabled = value; }
                dispose() { lights.splice(lights.indexOf(this), 1); }
            }
        }
    };
    runInNewContext(source, context);
    const player = { position: avatars[0] };
    const controller = context.createWorldPlacements({
        getScene: () => ({ meshes }), lookupAsset() {}, getAvatarPositions: () => avatars,
        getShadows() {}, terrainHeight: () => 0, trackGlbObstacle() {}, trackGatherable() {}
    });
    function receiver(name, minX, maxX) {
        const item = {
            name, isVisible: true, getBoundingInfo: () => ({
                boundingBox: { minimumWorld: { x: minX, z: -1 }, maximumWorld: { x: maxX, z: 2 } }
            })
        };
        meshes.push(item);
        return item;
    }
    return { controller, lights, player, avatars, meshes, receiver };
}

test('saved lumen values increase lantern power within the garden exposure budget', () => {
    const { controller, lights, receiver } = createFixture();
    receiver('ground-0,0', -16, 16);
    function render(parameters) {
        controller.setPlacements([{ asset: 'prop.lantern', uid: 'existing', x: 1, z: 1, parameters }]);
        controller.updateGardenLights();
        return lights[0];
    }

    assert.equal(render({}).intensity, 1.05);
    assert.equal(render({ lightIntensity: 2 }).intensity, 2);
    assert.equal(render({ lightLumens: 1.05 * 4 * Math.PI }).intensity, 1.05);
    const ordinary = render({ lightLumens: 280 }).intensity;
    const high = render({ lightLumens: 2000, lightIntensity: 2 }).intensity;
    assert.ok(1.05 < ordinary && ordinary < high && high < 3, { ordinary, high });
    assert.equal(render({ lightLumens: 5000 }).intensity, 3);
    assert.equal(render({ lightLumens: 0, lightIntensity: 2 }).intensity, 0);
});


test('six lamps light both chunks independently of the player position', () => {
    const { controller, lights, player, receiver } = createFixture();
    const near = receiver('ground-0,0', -16, 16);
    const far = receiver('ground-1,0', 16, 48);
    const object = receiver('object', 30, 31);
    controller.setPlacements([0, 2, 4, 28, 30, 32].map(x => ({
        asset: 'prop.lantern', uid: String(x), x, z: 1
    })));
    controller.updateGardenLights();
    assert.equal(lights.filter(light => light.enabled).length, 6);
    assert.equal(lights.filter(light => light.includedOnlyMeshes?.includes(near)).length, 3);
    assert.equal(lights.filter(light => light.includedOnlyMeshes?.includes(far)).length, 3);
    assert.equal(lights.filter(light => light.includedOnlyMeshes?.includes(object)).length, 2);
    const original = lights.map(light => ({ name: light.name, position: { ...light.position } }));
    player.position.x = 31;
    controller.updateGardenLights();
    assert.deepEqual(lights.map(light => ({ name: light.name, position: { ...light.position } })), original);
});


test('manual switching ignores avatar distance and extinguishes the glass', () => {
    const { controller, lights, avatars, meshes, receiver } = createFixture();
    receiver('ground-0,0', -16, 16);
    avatars.length = 0;
    const lamp = { asset: 'prop.lantern', uid: 'manual', x: 1, z: 1 };
    controller.setPlacements([{ ...lamp, parameters: { activationDistance: 0 } }]);
    controller.updateGardenLights();
    const lit = meshes.find(mesh => mesh.name === 'place-glass-manual-1');
    const unlit = meshes.find(mesh => mesh.name === 'place-glass-manual-0');
    assert.deepEqual([lights[0].intensity, lit.isVisible, unlit.isVisible], [1.05, true, false]);
    const receivers = lights[0].includedOnlyMeshes;
    controller.applyPlacementOp({ kind: 'customize', uid: lamp.uid, parameters: { lightEnabled: 0 } });
    controller.updateGardenLights();
    assert.deepEqual([lights[0].intensity, lit.isVisible, unlit.isVisible], [0, false, true]);
    assert.equal(lights[0].enabled, true);
    assert.equal(lights[0].includedOnlyMeshes, receivers);
});

test('a nearby avatar activates the sensor up to its boundary unless switched off', () => {
    const { controller, lights, player, avatars, receiver } = createFixture();
    receiver('ground-0,0', -16, 16);
    player.position.x = 4.01;
    const uid = 'sensor';
    const parameters = { activationDistance: 4 };
    controller.setPlacements([{ asset: 'prop.lantern', uid, x: 0, z: 0, parameters }]);
    controller.updateGardenLights();
    assert.equal(lights.length, 1);
    assert.equal(lights[0].intensity, 0);
    const receivers = lights[0].includedOnlyMeshes;
    avatars.push({ x: 4, y: 80, z: 0 });
    controller.updateGardenLights();
    assert.equal(lights[0].intensity, 1.05);
    avatars.pop();
    controller.updateGardenLights();
    assert.equal(lights[0].intensity, 0);
    player.position.x = 0;
    controller.applyPlacementOp({ kind: 'customize', uid, parameters: { ...parameters, lightEnabled: 0 } });
    controller.updateGardenLights();
    assert.equal(lights[0].intensity, 0);
    controller.applyPlacementOp({ kind: 'customize', uid, parameters: { ...parameters, lightEnabled: 1 } });
    controller.updateGardenLights();
    assert.equal(lights[0].intensity, 1.05);
    assert.equal(lights[0].includedOnlyMeshes, receivers);
});

test('the action selects the nearest reachable lantern even when its light is off', () => {
    const { controller, meshes } = createFixture();
    const lamp = (uid, x, y = 0) => ({
        uid, asset: 'prop.lantern', x, y, z: 0, parameters: { lightEnabled: 0 }
    });
    controller.setPlacements([lamp('far', 2), lamp('near', 1), lamp('above', 0, 5)]);
    const player = { x: 0, y: 0, z: 0 };
    assert.equal(controller.nearbyLantern(player), 'near');
    const close = meshes.find(mesh => mesh.name === 'place-near');
    close.isEnabled = () => false;
    assert.equal(controller.nearbyLantern(player), 'far');
    assert.equal(controller.nearbyLantern({ ...player, x: -0.01 }), null);
    controller.applyPlacementOp({ kind: 'remove', uid: 'far' });
    assert.equal(controller.nearbyLantern(player), null);
});

test('a crowded receiver retains its closest lamp slots while switching', () => {
    const { controller, receiver, lights } = createFixture();
    const ground = receiver('ground-0,0', -16, 16);
    const object = receiver('object', -1, 1);
    controller.setPlacements([0, 2, 4].map(x => ({ asset: 'prop.lantern', uid: String(x), x, z: 0 })));
    controller.updateGardenLights();
    const bindings = lights.map(light => light.includedOnlyMeshes);
    controller.applyPlacementOp({ kind: 'customize', uid: '0', parameters: { lightEnabled: 0 } });
    controller.updateGardenLights();
    assert.equal(lights[0].intensity, 0);
    assert.equal(lights.filter(light => light.includedOnlyMeshes.includes(ground)).length, 3);
    assert.deepEqual(lights.filter(light => light.includedOnlyMeshes.includes(object)).map(light => light.name),
        ['garden-light-0', 'garden-light-2']);
    lights.forEach((light, i) => assert.equal(light.includedOnlyMeshes, bindings[i]));
});
