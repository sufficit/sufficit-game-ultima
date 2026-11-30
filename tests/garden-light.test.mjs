import assert from 'node:assert/strict';
import { readFile } from 'node:fs/promises';
import { runInNewContext } from 'node:vm';
import test from 'node:test';

const source = await readFile(new URL('../src/wwwroot/js/game-placements.js', import.meta.url), 'utf8');

test('saved lumen values increase lantern power within the garden exposure budget', () => {
    const lights = [];
    const vector = () => ({
        set(x, y, z) { Object.assign(this, { x, y, z }); },
        copyFrom(point) { Object.assign(this, point); }
    });
    function mesh() {
        return { position: vector(), scaling: vector(), rotation: {}, onDisposeObservable: { addOnce() {} } };
    }

    const context = {
        BABYLON: {
            StandardMaterial: class {},
            Color3: class { static FromInts(...rgb) { return rgb; } },
            Vector3: { Zero: vector },
            MeshBuilder: { CreateBox: mesh, CreateCylinder: mesh },
            Mesh: { MergeMeshes: () => ({ createInstance: mesh }) },
            Light: { INTENSITYMODE_AUTOMATIC: 0, INTENSITYMODE_LUMINOUSPOWER: 1 },
            PointLight: class {
                position = vector();
                constructor() { lights.push(this); }
                setEnabled(value) { this.enabled = value; }
            }
        }
    };
    runInNewContext(source, context);
    const controller = context.createWorldPlacements({
        scene: {}, lookupAsset() {}, getPlayer: () => ({ position: { x: 0, z: 0 } }),
        getShadows() {}, terrainHeight: () => 0, trackGlbObstacle() {}, trackGatherable() {}
    });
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
    assert.equal(render({ lightLumens: 0, lightIntensity: 2 }).enabled, false);
});
