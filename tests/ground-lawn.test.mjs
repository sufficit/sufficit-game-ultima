import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import test from 'node:test';
import { runInNewContext } from 'node:vm';

const browser = {};
runInNewContext(readFileSync(new URL('../src/wwwroot/js/game-ground-lawn.js', import.meta.url), 'utf8'), browser);
const { paint } = browser.UltimaGroundLawn;

test('the ground shares the lawn and dirt alpha masks and updates it in place after terrain edits', () => {
    const uploads = [];
    const mask = { update: pixels => uploads.push(Array.from(pixels)), dispose: () => uploads.push('disposed') };
    const plugins = new Map();
    const material = { pluginManager: { getPlugin: name => plugins.get(name) } };
    const B = {
        Texture: { CLAMP_ADDRESSMODE: 0, BILINEAR_SAMPLINGMODE: 2 },
        Constants: { TEXTURETYPE_UNSIGNED_BYTE: 0 },
        RawTexture: {
            CreateRGBATexture(pixels, width, height, _scene, mipMaps, invertY, sampling, type) {
                assert.deepEqual([width, height, mipMaps, invertY, sampling, type], [2, 2, false, false, 2, 0]);
                mask.update(pixels);
                return mask;
            }
        },
        MaterialPluginBase: class {
            constructor(_material, name) { plugins.set(name, this); }
            _enable() {}
        }
    };
    const plane = new Uint8Array([0, 0, 0, 196, 0, 0, 0, 80, 0, 0, 0, 0, 0, 0, 0, 96]);
    const dirt = new Uint8Array([0, 0, 0, 0, 0, 0, 0, 104, 0, 0, 0, 184, 0, 0, 0, 48]);
    paint(B, {}, material, {}, {}, plane, dirt, 2);
    plane[3] = 0;
    dirt[3] = 184;
    paint(B, {}, material, {}, {}, plane, dirt, 2);
    plugins.get('GardenLawnSurface').dispose();
    assert.deepEqual(uploads, [[196, 0, 0, 255, 80, 104, 0, 255, 0, 184, 0, 255, 96, 48, 0, 255],
        [0, 184, 0, 255, 80, 104, 0, 255, 0, 184, 0, 255, 96, 48, 0, 255], 'disposed']);
});
