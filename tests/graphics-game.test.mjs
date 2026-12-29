import assert from 'node:assert/strict';
import { copyFileSync, mkdirSync, mkdtempSync, rmSync } from 'node:fs';
import { tmpdir } from 'node:os';
import path from 'node:path';
import test from 'node:test';
import { pathToFileURL } from 'node:url';

const scripts = new URL('../src/wwwroot/js/', import.meta.url);

// js/graphics-game.js is the page side of the Sufficit.Graphics scene: it hands the canvas to a worker and reports
// the view's size. It loads its companions by relative address, so it runs unchanged from a folder with the same
// layout, with a worker that only records what it is asked and answers the settings. The scene itself is covered by
// the browser scenarios (graphics-resolution).
async function openPage(t, search = '') {
    const root = mkdtempSync(path.join(tmpdir(), 'ultima-graphics-game-'));
    mkdirSync(path.join(root, 'js'));
    for (const file of ['graphics-game.js', 'graphics-ground-tiles.js', 'graphics-eye-image.js', 'graphics-cast-portraits.js', 'graphics-timing.js', 'graphics-telemetry.js',
        'mouse-look.js', 'gamepad-input.js', 'touch-wheel.js'])
        copyFileSync(new URL(file, scripts), path.join(root, 'js', file));
    const sent = [], listeners = new Map();
    let resized;
    globalThis.location = { search };
    globalThis.devicePixelRatio = 2;
    globalThis.document = { documentElement: { dataset: {} } };
    globalThis.window = { addEventListener() {}, removeEventListener() {} };
    globalThis.ResizeObserver = class {
        constructor(action) { resized = action; }
        observe() {}
        disconnect() {}
    };
    globalThis.Worker = class {
        constructor() {
            this.addEventListener = (type, action) =>
                listeners.set(type, new Set([...(listeners.get(type) ?? []), action]));
            this.removeEventListener = (type, action) => listeners.get(type)?.delete(action);
        }
        postMessage(message) {
            sent.push(message);
            if (message.type === 'settings') queueMicrotask(() => this.answer({ type: 'answer', id: message.id, json: 'true' }));
        }
        answer = (data) => { for (const action of listeners.get('message') ?? []) action({ data }); };
        terminate() {}
    };
    const scene = await import(pathToFileURL(path.join(root, 'js', 'graphics-game.js')).href);
    t.after(() => {
        scene.stop();
        for (const name of ['location', 'devicePixelRatio', 'document', 'window', 'ResizeObserver', 'Worker'])
            delete globalThis[name];
        rmSync(root, { recursive: true, force: true });
    });
    return { scene, sent, answer: (data) => workerAnswer(data), resized: () => resized() };

    function workerAnswer(data) {
        for (const action of [...(listeners.get('message') ?? [])]) action({ data });
    }
}

const canvas = () => ({
    clientWidth: 1920, clientHeight: 1080, transferControlToOffscreen: () => ({}),
    addEventListener() {}, removeEventListener() {},
});

test('the game page reports the CSS size, the native ratio and the scene scale for the engine to decide', async (t) => {
    const page = await openPage(t);
    const called = [];
    page.scene.start(canvas(), { invokeMethodAsync: (name) => called.push(name) }, true, {}, 0);
    assert.deepEqual(page.sent[0].size, { width: 1920, height: 1080, ratio: 2, scale: 0 },
        'automatic is scale 0 with the native ratio, not a ratio of its own');
    page.answer({ type: 'ready' });
    assert.deepEqual(page.sent[1], { type: 'size', width: 1920, height: 1080, ratio: 2, scale: 0 });
    assert.deepEqual(called, ['Ready']);
    assert.equal(await page.scene.applyGraphicsOptions(.5, []), true);
    assert.deepEqual(page.sent.slice(2).map((message) => [message.type, message.scale]), [['settings', undefined], ['size', .5]]);
    page.resized();
    assert.deepEqual(page.sent.at(-1), { type: 'size', width: 1920, height: 1080, ratio: 2, scale: .5 },
        'a resize of the view keeps the scale the player chose');
    await page.scene.applyGraphicsOptions(.5, []);
    assert.deepEqual(page.sent.slice(5).map((message) => message.type), ['settings'], 'an unchanged scale resizes nothing');
});

test('leaving the page ends the worker, and a page restored from the cache loads again', async (t) => {
    const page = await openPage(t), events = new Map();
    let ended = 0, reloads = 0;
    globalThis.window = {
        addEventListener: (type, action) => events.set(type, action),
        removeEventListener: (type, action) => { if (events.get(type) === action) events.delete(type); },
    };
    globalThis.location.reload = () => reloads++;
    globalThis.Worker.prototype.terminate = () => ended++;
    page.scene.start(canvas(), { invokeMethodAsync() {} }, true, {}, 0);
    page.answer({ type: 'ready' });
    events.get('pageshow')({ persisted: false });
    assert.equal(reloads, 0, 'the first show of a page reloads nothing');
    events.get('pagehide')({ persisted: true });
    assert.equal(ended, 1);
    const sent = page.sent.length;
    page.resized();
    assert.equal(page.sent.length, sent, 'an ended worker receives nothing');
    events.get('pageshow')({ persisted: true });
    assert.equal(reloads, 1);
    page.scene.stop();
    assert.equal(ended, 1, 'the worker ends once');
    assert.equal(events.size, 0, 'stopping the scene stops listening to the page');
});

test('the mechanics, terrain and content the environment states reach the worker', async (t) => {
    const page = await openPage(t);
    page.scene.start(canvas(), { invokeMethodAsync() {} }, true, {}, 0, '', '', 511, '{"carry":false}', '{"halfSize":64}', '{"items":[]}');
    assert.equal(page.sent[0].mechanics, '{"carry":false}');
    assert.equal(page.sent[0].terrain, '{"halfSize":64}');
    assert.equal(page.sent[0].content, '{"items":[]}');
    page.answer({ type: 'ready' }); // Ends the start, whose time limit would keep the process open.
});

test('?walk=1 walks the player in a circle once the scene is ready, without saving or sharing the position', async (t) => {
    const { walkStick, WALK_LAP, WALK_LEG } = await import(new URL('graphics-timing.js', scripts).href);
    const near = (actual, expected) => actual.forEach((value, i) => assert.ok(Math.abs(value - expected[i]) < 1e-9));
    near(walkStick(0), [0, 1]);
    near(walkStick(WALK_LAP / 4), [1, 0]);
    near(walkStick(WALK_LAP), [0, 1]);
    near(walkStick(1, 90), [1, 0]);
    near(walkStick(WALK_LEG + 1, 90), [-1, 0]);
    near(walkStick(2 * WALK_LEG + 1, 90), [1, 0]);
    near(walkStick(-1, 90), [0, 0]);
    t.after(() => { delete globalThis.game; });
    for (const [search, walks] of [['', false], ['?walk=1', true]]) {
        await t.test(search || 'without the parameter', async (t) => {
            const page = await openPage(t, search), saved = [];
            delete globalThis.game;
            page.scene.start(canvas(), { invokeMethodAsync() {} }, true, {}, 0);
            globalThis.game = { sendPose: (...pose) => saved.push(pose) };
            assert.equal(page.sent.some((message) => message.type === 'input'), false, 'nothing walks before the scene is ready');
            page.answer({ type: 'ready' });
            const sticks = () => page.sent.filter((message) => message.type === 'input' && message.method === 'stick');
            assert.equal(sticks().length > 0, walks);
            page.answer({ type: 'pose', pose: [1, 2, 3] });
            assert.deepEqual(saved, walks ? [] : [[1, 2, 3]], 'only a player who walks by hand is saved and shared');
            if (walks) {
                assert.equal(sticks()[0].args[0], 'move');
                page.scene.stop();
                assert.deepEqual(sticks().at(-1).args, ['move', 0, 0], 'stopping releases the stick');
            }
        });
    }
});

test('?walk=1&from= starts the walk at that point, and only the walk', async (t) => {
    const gpu = Object.getOwnPropertyDescriptor(globalThis, 'navigator');
    Object.defineProperty(globalThis, 'navigator', { configurable: true, value: { gpu: { requestAdapter: async () => ({ info: {} }) } } });
    t.after(() => { delete globalThis.game; if (gpu) Object.defineProperty(globalThis, 'navigator', gpu); else delete globalThis.navigator; });
    const saved = { x: 4, z: 5, ry: 1 };
    for (const [search, expected] of [['?walk=1&from=-6.5,2', { x: -6.5, z: 2, ry: 0 }], ['?walk=1&from=0,0', { x: 0, z: 0, ry: 0 }],
        ['?from=-6.5,2', saved], ['?walk=1&from=-6.5', saved], ['?walk=1&from=a,2', saved], ['?walk=1', saved]])
        await t.test(search, async (t) => {
            const page = await openPage(t, search);
            globalThis.document.getElementById = canvas;
            globalThis.game = { attachInput() {}, sendPose() {}, restorePose: async () => saved };
            const started = page.scene.startHost('game-canvas', { invokeMethodAsync() {} }, {}, 'garden', 1, null);
            for (let i = 0; i < 100 && !page.sent.length; i++) await Promise.race([started, new Promise((resolve) => setImmediate(resolve))]);
            page.answer({ type: 'ready' });
            await started;
            assert.deepEqual(page.sent.filter((message) => message.kind === 'spawn').map((message) => JSON.parse(message.json)), [expected]);
        });
});

test('?at= keeps the world instant it fixes: neither the browser clock nor the world clock replaces it', async (t) => {
    const gpu = Object.getOwnPropertyDescriptor(globalThis, 'navigator');
    Object.defineProperty(globalThis, 'navigator', { configurable: true, value: { gpu: { requestAdapter: async () => ({ info: {} }) } } });
    t.after(() => { delete globalThis.game; if (gpu) Object.defineProperty(globalThis, 'navigator', gpu); else delete globalThis.navigator; });
    for (const [search, times] of [['', 2], ['?at=1798383600000', 0]]) {
        await t.test(search || 'without the parameter', async (t) => {
            const page = await openPage(t, search);
            globalThis.document.getElementById = canvas;
            globalThis.game = { attachInput() {}, sendPose() {}, restorePose: async () => ({ x: 0, z: 0, ry: 0 }) };
            const started = page.scene.startHost('game-canvas', { invokeMethodAsync() {} }, {}, 'garden', 1, null);
            for (let i = 0; i < 100 && !page.sent.length; i++) await Promise.race([started, new Promise((resolve) => setImmediate(resolve))]);
            assert.ok(page.sent.length, 'the scene starts');
            page.answer({ type: 'ready' });
            await started;
            globalThis.game.renderHost('syncWorldTime', [1798340000000]);
            assert.equal(page.sent.filter((message) => JSON.stringify(message).includes('"time"')).length, times);
            assert.equal(page.sent[0].epoch, search ? 1798383600000 : NaN);
        });
    }
});

test('?debugView and ?overdraw=1 ask the scene for a debug view, and nothing else does', async (t) => {
    for (const [search, expected] of [['?overdraw=1', [{ type: 'world', kind: 'debugView', json: '18' }]], ['?debugView=15', [{ type: 'world', kind: 'debugView', json: '15' }]],
        ['?overdraw=0', []], ['?debugView=x', []], ['', []]])
        await t.test(search || 'no option', async (t) => {
            const page = await openPage(t, search);
            page.scene.start(canvas(), { invokeMethodAsync() {} }, true, {}, 0);
            assert.deepEqual(page.sent.filter((message) => message.kind === 'debugView'), expected);
            page.answer({ type: 'ready' }); // Ends the start, whose time limit would keep the process open.
        });
});

test('the standalone scene page starts at the native ratio', async (t) => {
    const page = await openPage(t);
    page.scene.start(canvas(), { invokeMethodAsync() {} });
    assert.deepEqual(page.sent[0].size, { width: 1920, height: 1080, ratio: 2, scale: 1 });
});

test('a WebGPU adapter emulated on the processor does not start the scene unless the address insists', async (t) => {
    const page = await openPage(t);
    const native = Object.getOwnPropertyDescriptor(globalThis, 'navigator');
    t.after(() => Object.defineProperty(globalThis, 'navigator', native));
    const missing = (adapter) => {
        Object.defineProperty(globalThis, 'navigator', { configurable: true, value: { gpu: { requestAdapter: async () => adapter } } });
        return page.scene.webgpuMissing();
    };
    assert.equal(await missing(null), true);
    assert.equal(await missing({}), false, 'an adapter that says nothing about itself is accepted');
    assert.equal(await missing({ info: { vendor: 'nvidia', architecture: 'pascal', isFallbackAdapter: false } }), false);
    assert.equal(await missing({ info: { vendor: 'google', architecture: 'swiftshader' } }), true);
    assert.equal(await missing({ info: { vendor: 'x', isFallbackAdapter: true } }), true);
    globalThis.location.search = '?renderer=graphics';
    assert.equal(await missing({ info: { vendor: 'google', architecture: 'swiftshader' } }), false);
    assert.equal(await missing(null), true);
});

test('the on-screen measurement reports each side of a frame, slowest GPU pass first', async () => {
    const { frameP95, timingReport, watchPage } = await import(new URL('graphics-timing.js', scripts).href);
    assert.match(timingReport(null), /Aguardando/);
    assert.equal(frameP95([]), null);
    assert.equal(frameP95([...Array(95).fill(16), ...Array(5).fill(50)]), 16, 'five slow frames in a hundred stay outside');
    assert.equal(frameP95([...Array(94).fill(16), ...Array(6).fill(50)]), 50);
    assert.match(timingReport({ passes: {} }, { p95: 16.7, frames: 600 }), /p95 16\.7 em 600 quadros/);
    assert.match(timingReport({ passes: {}, frameP95Ms: 17.2, frameCount: 580 }), /da cena, ms: p95 17\.2 em 580 quadros/);
    assert.match(timingReport({ passes: {} }, { busy: 42, longest: 98.4, lag: 61 }), /ocupada: 42\.0% em tarefas longas, maior 98\.4 ms \| atraso de resposta p95 61\.0 ms/);
    assert.match(timingReport({ passes: {} }, { busy: null, longest: null, lag: 0 }), /ocupada: n\/d% em tarefas longas/);
    const watch = watchPage();
    try {
        await new Promise((resolve) => setTimeout(resolve, 70));
        const until = performance.now() + 150;
        while (performance.now() < until);
        await new Promise((resolve) => setTimeout(resolve, 20));
        assert.ok(watch.read().lag > 50, 'a blocked thread answers its timers late');
    } finally { watch.stop(); }
    const report = timingReport({ adapter: 'amd rdna-2', fps: 7.25, csharpMs: 90, encodeMs: 3, gpuMs: null,
        pixelRatio: .5, draws: 361, passes: { output: 2, opaque: 9 } }, { fps: 60, width: 1920, height: 1080, ratio: 1 });
    assert.match(report, /amd rdna-2/);
    assert.match(report, /C# 90\.0 \| envio 3\.0 \| placa \(média\) n\/d/);
    assert.match(report, /opaque 9\.0, output 2\.0/);
    assert.match(report, /jogo n\/d \| preparo do desenho n\/d/);
    const split = timingReport({ csharpMs: 9, advanceMs: 4, skyMs: 2, advance: { player: 1, terrain: 3 },
        build: { scene: .5, collect: 2, packet: 1 }, passes: {} });
    assert.match(split, /jogo 4\.0 \| preparo do desenho 5\.0 \(céu 2\.0\)/);
    assert.match(split, /Etapas do jogo, ms: terreno 3\.0, jogador 1\.0/);
    assert.match(split, /Etapas do preparo do desenho, ms: coleta 2\.0, pacote 1\.0, cena 0\.5/);
    assert.match(report, /Etapas do preparo do desenho, ms: n\/d/);
    assert.match(report, /Quadro medido no \.NET, ms: n\/d \| quadros que esperaram: n\/d/);
    assert.match(timingReport({ frameMs: 3.4, asyncFrames: 0, passes: {} }), /Quadro medido no \.NET, ms: 3\.4 \| quadros que esperaram: 0/);
    assert.match(timingReport({ asyncWaitMs: 120, rebuilds: 7, rebuildMs: 35.5, passes: {} }), /espera 120\.0 ms \| reconstruções da cena: 7 em 35\.5 ms/);
    assert.match(timingReport({ rebuild: { resources: 5, release: 2.5, sets: 0, parts: 28 }, scanMs: 1.2, passes: {} }),
        /Reconstrução acumulada por etapa, ms: lista de desenhos 28\.0, recursos 5\.0, liberação 2\.5, conjuntos na placa 0\.0 \| busca de mudanças por quadro 1\.2 ms/);
    assert.match(timingReport({ grassEmpty: 31, grassPending: false, player: [12.34, -5], passes: {} }), /Grama perto: 31 blocos vazios, completa \| posição 12\.3, -5\.0/);
    assert.match(timingReport({ wait: { start: 3, textures: 1800.5, pipelines: 40 }, passes: {} }),
        /Espera acumulada por motivo, ms: texturas 1800\.5, pipelines 40\.0, início 3\.0$/m);
    assert.match(report, /Espera acumulada por motivo, ms: n\/d/);
    const peaks = timingReport({ advancePeak: { player: 1, terrain: 98.4 }, chunkPeak: { surface: 12, material: 40.5 }, passes: {} });
    assert.match(peaks, /Maior quadro recente por etapa do jogo, ms: terreno 98\.4, jogador 1\.0/);
    assert.match(peaks, /ao montar um bloco de chão, ms: pintura 40\.5, relevo 12\.0/);
    assert.match(timingReport({ terrainPeak: { heights: 2, colours: 31.5 }, passes: {} }), /por etapa do terreno, ms: cores 31\.5, alturas 2\.0/);
    const paused = timingReport({ coverPeak: { near: 5, lawn: 654.8 }, coverPeakCollections: { near: 0, lawn: 2 }, passes: {} });
    assert.match(paused, /por camada de grama, ms: gramado 654\.8 \(limpezas de memória: 2\), perto 5\.0$/m);
    assert.match(timingReport({ grassEmpty: 0, grassPending: true, passes: {} }), /0 blocos vazios, faltam blocos \| posição n\/d, n\/d/);
    assert.match(report, /espera n\/d ms \| reconstruções da cena: n\/d em n\/d ms/);
});
