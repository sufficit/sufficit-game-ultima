import assert from 'node:assert/strict';
import { copyFileSync, mkdirSync, mkdtempSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { pathToFileURL } from 'node:url';

const scripts = new URL('../src/wwwroot/js/', import.meta.url);

// The worker loads its engine and the ground tiles by relative address, so it runs unchanged from a folder with the
// same layout, where the engine loader is a stub in place of the .NET runtime. The engine's own rule is covered by
// RulesSmoke (WorldSceneResolutionChecks).
async function openWorker(t, engine) {
    const root = mkdtempSync(path.join(tmpdir(), 'ultima-graphics-worker-'));
    for (const folder of ['js', 'terrain-wasm']) mkdirSync(path.join(root, folder));
    for (const file of ['graphics-worker.js', 'graphics-ground-tiles.js', 'graphics-eye-image.js'])
        copyFileSync(new URL(file, scripts), path.join(root, 'js', file));
    writeFileSync(path.join(root, 'terrain-wasm', 'host.js'), 'export const ready = globalThis.__ultimaEngine;');
    globalThis.__ultimaEngine = engine;
    const posted = [];
    let receive = null;
    globalThis.self = {
        location: { href: 'https://game.test/js/graphics-worker.js' },
        postMessage: (message) => posted.push(message),
        addEventListener: (type, action) => { if (type === 'message') receive = action; },
    };
    await import(pathToFileURL(path.join(root, 'js', 'graphics-worker.js')).href);
    t.after(() => {
        delete globalThis.self;
        delete globalThis.__ultimaEngine;
        rmSync(root, { recursive: true, force: true });
    });
    const interval = globalThis.setInterval;
    return {
        posted,
        // The scene reports its pose on an interval that the test does not schedule.
        send: async (data) => {
            globalThis.setInterval = () => 0;
            try { await receive({ data }); } finally { globalThis.setInterval = interval; }
        },
    };
}

test('the scene draws at the ratio the engine returns for the size, the native ratio and the scene scale', async (t) => {
    const asked = [], started = [], resized = [];
    const worker = await openWorker(t, {
        GraphicsPixelRatio: (...inputs) => { asked.push(inputs); return 1234; },
        StartGraphics: async (...inputs) => { started.push(inputs); },
        ResizeGraphics: (...inputs) => { resized.push(inputs); },
    });
    await worker.send({ type: 'init', canvas: {}, size: { width: 1920, height: 1080, ratio: 2, scale: 0 }, authoredScene: 'office' });
    assert.deepEqual(asked, [[1920, 1080, 2, 0]]);
    assert.equal(started[0][4], 1234, 'the scene starts at the ratio the engine chose, not at the native one');
    assert.deepEqual(worker.posted, [{ type: 'ready' }]);
    await worker.send({ type: 'size', width: 880, height: 600, ratio: 2, scale: .5 });
    assert.deepEqual(asked[1], [880, 600, 2, .5]);
    assert.deepEqual(resized, [[880, 600, 1234]], 'a resize asks the engine again');
});

test('an engine without the rule keeps the ratio the page sent, times the scene scale', async (t) => {
    const started = [], resized = [];
    const worker = await openWorker(t, {
        StartGraphics: async (...inputs) => { started.push(inputs); },
        ResizeGraphics: (...inputs) => { resized.push(inputs); },
    });
    await worker.send({ type: 'init', canvas: {}, size: { width: 1920, height: 1080, ratio: 2, scale: .5 }, authoredScene: 'office' });
    assert.equal(started[0][4], 1);
    // A page that predates the scale sends the final ratio alone.
    await worker.send({ type: 'size', width: 1920, height: 1080, ratio: 2 });
    assert.deepEqual(resized, [[1920, 1080, 2]]);
});

test('the switches of the player reach the engine at the start and while playing', async (t) => {
    const started = [], applied = [];
    const worker = await openWorker(t, {
        StartGraphics: async (...inputs) => { started.push(inputs); },
        ApplyGraphicsOptions: (...inputs) => { applied.push(inputs); return true; },
    });
    await worker.send({ type: 'init', canvas: {}, size: { width: 800, height: 600, ratio: 1 }, authoredScene: 'office', features: 1023,
        mechanics: '{"carry":true}', terrain: '{"halfSize":64}', content: '{"items":[]}' });
    assert.deepEqual(started[0].slice(-4), [1023, '{"carry":true}', '{"halfSize":64}', '{"items":[]}'],
        'the environment\'s mechanics, terrain and content come last');
    await worker.send({ type: 'settings', id: 7, levels: [1, 100, 1, 100, 0, 509] });
    assert.deepEqual(applied, [[1, 100, 1, 100, 0, 509]]);
    assert.deepEqual(worker.posted.at(-1), { type: 'answer', id: 7, json: 'true' });
});
