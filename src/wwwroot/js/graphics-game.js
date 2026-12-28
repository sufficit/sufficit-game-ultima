// Page side of the Sufficit.Graphics game scene in a dedicated worker (docs/PLAN-GRAPHICS-RENDERER.md): transfers the
// canvas, reports its size and forwards keyboard, drag and wheel input. The worker sets
// document.documentElement.dataset.graphicsGame to "ready" or to the start error. In both modes
// globalThis.ultimaGraphicsStats() resolves the renderer statistics (fps, C# and encode time, GPU time with ?gpuTiming=1).
let worker = null;
let detach = null;
let hideTiming = null;
let stopTelemetry = null;
let stopWalk = null;
let hostPage = null;
let resizeHost = null;
let statsId = 0, castRevision = 0;
const pendingStats = new Map();
const gpuTiming = new URLSearchParams(location.search).get('gpuTiming') === '1';
// ?walk=1 walks the player in a wide circle, to measure the scene in motion; its position is neither saved nor shared.
const walking = new URLSearchParams(location.search).get('walk') === '1';
// ?walk=1&heading=<degrees> walks back and forth along one line instead, to test one obstacle.
const walkHeading = parseFloat(new URLSearchParams(location.search).get('heading'));
// ?walk=1&wait=<seconds> stands still first, so the walk meets the objects already loaded.
const walkWait = Math.max(0, parseFloat(new URLSearchParams(location.search).get('wait')) || 0);
// ?walk=1&from=<x>,<z> starts the walk at that point of the world, next to the obstacle to test.
const walkFrom = (new URLSearchParams(location.search).get('from') ?? '').split(',').map(parseFloat);
// ?at=<epoch ms> fixes the world instant the scene lights (captures and calibration).
const epoch = Number(new URLSearchParams(location.search).get('at')) || NaN;
// ?lampScale=<candela per intensity unit> and ?lampDayRatio=<day share> override the garden lanterns' light
// (NaN keeps the scene's defaults).
const lampScale = Number(new URLSearchParams(location.search).get('lampScale')) || NaN;
const lampDayRatio = Number(new URLSearchParams(location.search).get('lampDayRatio')) || NaN;

// Main-thread mode: the Blazor page answers through its .NET reference and receives the decoded ground tiles.
import { tileSize } from './graphics-ground-tiles.js';
import { castPortraits } from './graphics-cast-portraits.js';
import { showTiming, startWalk } from './graphics-timing.js';
import { reportPerformance, telemetryEnabled } from './graphics-telemetry.js';
export { loadGroundTiles } from './graphics-ground-tiles.js';
export { loadEyeImage } from './graphics-eye-image.js';
export const groundTileSize = () => tileSize;

// The weather the player chose in the game's settings (the same preference the Babylon.js game reads).
function weatherPreference() {
    try { return localStorage.getItem('ultima.clima') || 'clear'; } catch { return 'clear'; }
}

export function exposeMain(page) {
    globalThis.ultimaGraphicsStats = () => page.invokeMethodAsync('Stats').then((json) => json && JSON.parse(json));
    globalThis.ultimaGraphicsWorld = (kind, json) => page.invokeMethodAsync('World', kind, json);
    if (weatherPreference() !== 'clear') globalThis.ultimaGraphicsWorld('weather', weatherPreference());
}

// host: the game page (Index) drives this scene, so it also receives ticks, the interaction keys and the calls the
// page makes through window.game (see hostCall).
export function start(canvas, page, host = false, bridge = null, initialScale = 1, authoredScene = '', profile = '', features = undefined, mechanics = '', terrain = '', content = '') {
    const off = canvas.transferControlToOffscreen();
    worker = new Worker(new URL('graphics-worker.js', import.meta.url), { type: 'module' });
    window.addEventListener('pagehide', leavePage);
    window.addEventListener('pageshow', returnToPage);
    let finishStartup;
    const startup = host ? new Promise((resolve, reject) => {
        const timeout = setTimeout(() => finish(new Error('Tempo esgotado ao iniciar WebGPU.')), 120000);
        function finish(error) {
            clearTimeout(timeout);
            worker.removeEventListener('message', onMessage);
            worker.removeEventListener('error', onError);
            if (error) reject(error); else resolve();
        }
        finishStartup = finish;
        function onMessage({ data }) {
            if (data?.type === 'fatal') finish(new Error(data.message));
        }
        function onError(event) { finish(new Error(event.message || 'Falha ao iniciar o worker gráfico.')); }
        worker.addEventListener('message', onMessage);
        worker.addEventListener('error', onError);
    }) : null;
    let viewportScale = initialScale;
    // The worker asks the engine for the ratio to draw at from the native ratio and the scene's scale (0: automatic).
    const size = () => ({ width: Math.max(1, canvas.clientWidth), height: Math.max(1, canvas.clientHeight), ratio: (globalThis.devicePixelRatio || 1), scale: viewportScale });
    worker.addEventListener('message', (e) => {
        const msg = e.data || {};
        if (msg.type === 'ready') {
            document.documentElement.dataset.graphicsGame = 'ready';
            if (walking && !stopWalk) stopWalk = startWalk((x, y) => worker?.postMessage({ type: 'input', method: 'stick', args: ['move', x, y] }), walkHeading, walkWait);
            // A resize during engine startup may have arrived before its canvas was ready.
            worker.postMessage({ type: 'size', ...size() });
            if (host) {
                resizeHost = scale => {
                    if (viewportScale === scale) return;
                    viewportScale = scale;
                    worker.postMessage({ type: 'size', ...size() });
                };
                finishStartup();
                page?.invokeMethodAsync('Ready');
            }
        }
        // On the game page the pose takes the page's own route: saved for the next visit, the peers and the session.
        else if (msg.type === 'pose' && walking) return;
        else if (msg.type === 'pose' && host) globalThis.game.sendPose(msg.pose[0], msg.pose[1], msg.pose[2]);
        else if (msg.type === 'pose') page?.invokeMethodAsync('Pose', msg.pose[0], msg.pose[1], msg.pose[2]);
        else if (msg.type === 'worldOp' && host) page?.invokeMethodAsync('WorldCommand', JSON.parse(msg.json));
        else if (msg.type === 'answer') {
            pendingStats.get(msg.id)?.(JSON.parse(msg.json));
            pendingStats.delete(msg.id);
        }
        else if (msg.type === 'hud' && host) globalThis.UltimaWorldHud?.draw(JSON.parse(msg.json));
        else if (msg.type === 'pushGauge' && host) globalThis.UltimaPushGauge?.draw(msg.gauge);
        else if (msg.type === 'events' && host) {
            for (const event of JSON.parse(msg.json)) {
                if (event.status) page?.invokeMethodAsync('BackpackStatus', event.status);
                else if (event.inputMode) inputMode(event.inputMode);
                else if (event.cameraView) globalThis.game.onCameraView(event.cameraView.view, event.cameraView.capture);
                else if (event.interact) page?.invokeMethodAsync('Interact');
                else if (event.close) page?.invokeMethodAsync('Close');
                else if (event.worldOp) page?.invokeMethodAsync('WorldCommand', event.worldOp);
                else if (event.marker) page?.invokeMethodAsync('AnimationMarker', event.marker.name, event.marker.payload, event.marker.target);
            }
        }
        else if (msg.type === 'tick' && host) page?.invokeMethodAsync('Tick', ...msg.tick.slice(0, 4), !!msg.tick[4], !!msg.tick[5]);
        else if (msg.type === 'stats') {
            pendingStats.get(msg.id)?.(msg.json && JSON.parse(msg.json));
            pendingStats.delete(msg.id);
        }
        else if (msg.type === 'fatal') document.documentElement.dataset.graphicsGame = 'error: ' + msg.message;
    });
    // The game page reports its frame timing by itself, with the time of each pass where the card can measure it.
    const build = globalThis.game?.browser?.build?.(), api = globalThis.game?.net?.info?.()?.api;
    const telemetry = host && !!api && telemetryEnabled(build);
    worker.postMessage({ type: 'init', canvas: off, size: size(), gpuTiming: gpuTiming || telemetry, epoch, lampScale, lampDayRatio, authoredScene, profile, features, mechanics, terrain, content }, [off]);
    // Test hook: the same world updates the live session sends (kind: edits, placements, remotes).
    globalThis.ultimaGraphicsWorld = (kind, json) => worker?.postMessage({ type: 'world', kind, json });
    if (!authoredScene && weatherPreference() !== 'clear') globalThis.ultimaGraphicsWorld('weather', weatherPreference());
    // The dust settings this browser saved (game.dust); later changes arrive through hostCall.
    if (!authoredScene && globalThis.game?.dust) globalThis.ultimaGraphicsWorld('dust', JSON.stringify(globalThis.game.dust.get()));
    // ?crowd=<walkers>, up to 300: the animated crowd used to measure many characters.
    const crowd = Math.floor(Number(new URLSearchParams(location.search).get('crowd')) || 0);
    if (!authoredScene && crowd > 0) globalThis.ultimaGraphicsWorld('crowd', String(Math.min(300, crowd)));
    // ?debugView=<number>: a view of Sufficit.Graphics' DebugView instead of the lit scene, to time or see one part of the
    // shading (1: textures without light, 15: sun shadow only). ?overdraw=1 is view 18, the surfaces each pixel shades.
    const query = new URLSearchParams(location.search);
    const debugView = query.get('overdraw') === '1' ? 18 : Math.floor(Number(query.get('debugView')) || 0);
    if (debugView > 0) globalThis.ultimaGraphicsWorld('debugView', String(debugView));
    globalThis.ultimaGraphicsStats = () => new Promise((resolve) => {
        const id = ++statsId;
        pendingStats.set(id, resolve);
        worker?.postMessage({ type: 'stats', id });
    });
    if (gpuTiming) hideTiming = showTiming(canvas, globalThis.ultimaGraphicsStats);
    if (telemetry) stopTelemetry = reportPerformance(canvas, globalThis.ultimaGraphicsStats, { api, build });
    const observer = new ResizeObserver(() => worker?.postMessage({ type: 'size', ...size() }));
    observer.observe(canvas);
    if (host && globalThis.game) {
        // The game page: its own input bridge (keyboard, mouse look, touch sticks, gamepad, clicks) delivers to this
        // scene through hostCall, exactly as it delivers to the Babylon.js game.
        globalThis.game.renderHost = hostCall;
        globalThis.game.queryHost = hostQuery;
        hostPage = page;
        Promise.all(['./mouse-look.js', './gamepad-input.js', './touch-wheel.js'].map((file) => import(file)))
            .then((modules) => globalThis.game.attachInput(canvas, Object.assign({}, ...modules), bridge));
        detach = () => observer.disconnect();
        return startup;
    }
    // The test page: plain keys, drag and wheel.
    const key = (down) => (e) => { if (!e.repeat || !down) worker?.postMessage({ type: 'key', code: e.code, down }); };
    const keyDown = key(true), keyUp = key(false);
    const move = (e) => { if (e.buttons) worker?.postMessage({ type: 'drag', dx: e.movementX, dy: e.movementY }); };
    const wheel = (e) => { e.preventDefault(); worker?.postMessage({ type: 'wheel', delta: e.deltaY }); };
    window.addEventListener('keydown', keyDown);
    window.addEventListener('keyup', keyUp);
    canvas.addEventListener('pointermove', move);
    canvas.addEventListener('wheel', wheel, { passive: false });
    detach = () => {
        observer.disconnect();
        window.removeEventListener('keydown', keyDown);
        window.removeEventListener('keyup', keyUp);
        canvas.removeEventListener('pointermove', move);
        canvas.removeEventListener('wheel', wheel);
    };
}

// The renderer the deployment starts by default (index.html), for the game page to decide before it starts one.
export function defaultRenderer() {
    return document.querySelector('meta[name="ultima-renderer"]')?.content || 'babylon';
}

// A WebGPU adapter that runs on the processor (no usable graphics card, or a blocked driver) draws this scene at about
// one frame per second.
export function softwareAdapter(adapter) {
    const info = adapter?.info;
    return !!(info?.isFallbackAdapter ?? adapter?.isFallbackAdapter)
        || /swiftshader|llvmpipe|softpipe|software|lavapipe|basic render/i.test([info?.vendor, info?.architecture, info?.device, info?.description].join(' '));
}

// Whether this browser cannot start the scene at all. A missing WebGPU fails here, at once: the worker reaches the
// same answer only after booting its .NET runtime, and the game page waits all that time.
export async function webgpuMissing() {
    const gpu = globalThis.navigator?.gpu;
    if (!gpu) return true;
    // No answer in a few seconds counts as present: the worker's own start timeout still guards the page.
    let timer;
    const adapter = await Promise.race([
        // The same preference the renderer asks with, so the answer describes the adapter it will use.
        gpu.requestAdapter({ powerPreference: 'high-performance' }).catch(() => null),
        new Promise((resolve) => { timer = setTimeout(() => resolve('slow'), 4000); })
    ]);
    clearTimeout(timer);
    // ?renderer=graphics insists on the scene even on a software adapter (browser scenarios without a graphics card).
    const insists = new URLSearchParams(globalThis.location?.search ?? '').get('renderer') === 'graphics';
    return adapter === null || (!insists && softwareAdapter(adapter));
}

// The game page by its canvas id (Index with the Graphics renderer); bridge is the page's own callback reference,
// which its input bridge calls for Escape and the touch buttons.
export async function startHost(canvasId, page, bridge, environment, scale, levels, authoredScene = '', profile = '', mechanics = '', terrain = '', content = '') {
    if (await webgpuMissing()) throw new Error('WebGPU não está disponível neste navegador.');
    await start(document.getElementById(canvasId), page, true, bridge, scale, authoredScene, profile, levels?.[5], mechanics, terrain, content);
    if (levels && !await applyGraphicsOptions(scale, levels)) throw new Error('Falha ao aplicar os ajustes gráficos.');
    // The player returns where the last visit left it, by the rules of the engine (PlayerPoseRecord).
    const walk = authoredScene ? JSON.parse(authoredScene).walk : null;
    const pose = await globalThis.game.restorePose(environment, walk ? { x: walk.x, z: walk.z, ry: walk.yaw } : { x: 0, z: 0, ry: 0 }, null);
    if (walking && walkFrom.length === 2 && walkFrom.every(Number.isFinite)) world('spawn', JSON.stringify({ x: walkFrom[0], z: walkFrom[1], ry: 0 }));
    else if (pose.x || pose.z || pose.ry) world('spawn', JSON.stringify(pose));
    // Until the page's world clock answers, the sky follows the browser's clock, as the Babylon.js game does.
    // A fixed instant (?at=) stays: no clock replaces it.
    if (Number.isNaN(epoch)) world('time', String(Date.now()));
}

// The Blazor panel supplies a fraction of native DPR. Projection and pointer coordinates stay in CSS pixels.
export async function applyGraphicsOptions(scale, levels) {
    if (!resizeHost || !worker) return false;
    const id = ++statsId;
    let timeout;
    try {
        const accepted = await new Promise(resolve => {
            pendingStats.set(id, resolve);
            timeout = setTimeout(() => resolve(false), 5000);
            worker.postMessage({ type: 'settings', id, levels });
        });
        if (!accepted || !resizeHost) return false;
        resizeHost(scale);
        return true;
    } finally {
        clearTimeout(timeout);
        pendingStats.delete(id);
    }
}

// The device in use, for the page's control hints (body[data-input]), as the Babylon.js game reports it.
function inputMode(kind) {
    if (document.body) document.body.dataset.input = kind;
}

// Questions the page and the browser scenarios ask through window.game: the scene answers the ones it knows
// (GraphicsGameScene.Query) and null otherwise. Selecting a tool also sets the pointer.
function hostQuery(method, args) {
    if (method === 'build.mode') {
        const mode = args?.[0] || 'off';
        world('build', JSON.stringify({ mode, ...(args?.[1] ?? {}) }));
        // The page's input bridge follows the tool (the crosshair, the collection hover).
        globalThis.game.onBuildMode(mode);
        return Promise.resolve(mode);
    }
    if (method === 'applyWorldOp') {
        // One world op (a placement placed, removed or customized, or a surface edit).
        world('op', JSON.stringify(args?.[0] ?? null));
        return Promise.resolve(true);
    }
    return new Promise((resolve) => {
        const id = ++statsId;
        pendingStats.set(id, resolve);
        worker?.postMessage({ type: 'query', id, method, args: args ?? [] });
    });
}

// Calls the page makes through window.game that this scene understands; the rest has no Graphics counterpart yet.
function hostCall(method, args) {
    if (method === 'setFrozen') world('frozen', JSON.stringify([!!args[0], args[1] ?? null]));
    else if (method === 'setWeather') world('weather', String(args[0]));
    else if (method === 'setDustSettings') world('dust', JSON.stringify(args[0]));
    else if (method === 'characterDialogueLine') world('speech', JSON.stringify(args));
    else if (method === 'setCast') {
        const revision = ++castRevision;
        const receiver = worker;
        void castPortraits(args[0], globalThis.analyzeCastPortrait).then(cast => {
            if (worker === receiver && revision === castRevision) world('cast', JSON.stringify(cast));
        });
    }
    else if (method === 'selectStation') world('station', String(args[0] ?? ''));
    else if (method === 'resetPlayer') world('reset', '');
    else if (method === 'setCollectedResources') world('collected', JSON.stringify(args[0] ?? []));
    // The world as the page or a scenario hands it over directly (the live session uses GraphicsWorldView).
    else if (method === 'setWorldEdits') world('edits', JSON.stringify(args[0] ?? []));
    else if (method === 'setMapTiles') world('tiles', JSON.stringify(args[0] ?? {}));
    else if (method === 'setMapJobs') world('jobs', JSON.stringify(args[0] ?? []));
    else if (method === 'setPlacements') world('placements', JSON.stringify(args[0] ?? []));
    else if (method === 'input.cycleCameraView') world('view', '');
    // The page's input bridge (and automation through keyInput, camBias and terrainClick).
    else if (method === 'input.action') hostPage?.invokeMethodAsync('Interact');
    else if (method === 'input.inputMode') inputMode(args[0]);
    else if (method === 'input.padDisconnected') { if (document.body?.dataset.input === 'gamepad') inputMode('keyboard'); }
    else if (['input.key', 'input.stick', 'input.pad', 'input.padButtons', 'input.clear'].includes(method)) {
        worker?.postMessage({ type: 'input', method: method.slice(6), args });
    }
    else if (method === 'input.camera') {
        if (args[0] || args[1]) worker?.postMessage({ type: 'drag', dx: args[0] || 0, dy: args[1] || 0 });
        if (args[2]) worker?.postMessage({ type: 'wheel', delta: args[2] * (args[3] === 1 ? 40 : 1) });
    }
    else if (method === 'input.terrainHover') {
        // The pointer for the collection preview; null when it left the view.
        const box = document.getElementById('game-canvas')?.getBoundingClientRect();
        const at = args[0];
        worker?.postMessage(at && box ? { type: 'hover', x: at[0] / box.width, y: at[1] / box.height, aspect: box.width / box.height }
            : { type: 'hover', x: -1, y: -1, aspect: 1 });
    }
    else if (method === 'input.terrainClick') {
        const box = document.getElementById('game-canvas')?.getBoundingClientRect();
        if (box) worker?.postMessage({ type: 'click', x: args[0] / box.width, y: args[1] / box.height, aspect: box.width / box.height });
    }
    else if (method === 'syncWorldTime') { if (Number.isNaN(epoch)) world('time', String(args[0])); }
    // Peer-to-peer players (net.js) are remote bodies like the live session's.
    else if (method === 'addRemote') world('remotes', JSON.stringify([{ op: 'add', id: 'p2p-' + args[0], name: args[1] }]));
    else if (method === 'removeRemote') world('remotes', JSON.stringify([{ op: 'remove', id: 'p2p-' + args[0] }]));
    else if (method === 'updateRemote') world('remotes', JSON.stringify([{ op: 'pose', id: 'p2p-' + args[0], x: args[1], z: args[2], yaw: args[3] }]));
}

// Live world updates (C# GraphicsWorldView) for the rendering worker: kind is edits, placements or remotes.
export function world(kind, json) {
    worker?.postMessage({ type: 'world', kind, json });
}

// Leaving or reloading the page ends the worker at once, so its graphics device does not wait for the browser to
// collect the old page (or stay alive in the back/forward cache) while the next one draws.
function leavePage() {
    worker?.terminate();
    worker = null;
}

// A page restored from that cache has no scene anymore, and its canvas cannot be transferred twice: load it again.
function returnToPage(event) {
    if (event.persisted) globalThis.location.reload();
}

export function stop() {
    window.removeEventListener('pagehide', leavePage);
    window.removeEventListener('pageshow', returnToPage);
    resizeHost = null;
    hideTiming?.();
    hideTiming = null;
    stopWalk?.();
    stopWalk = null;
    stopTelemetry?.();
    stopTelemetry = null;
    detach?.();
    worker?.terminate();
    worker = null;
}
