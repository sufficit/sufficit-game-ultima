// Page side of the Sufficit.Graphics game scene in a dedicated worker (docs/PLAN-GRAPHICS-RENDERER.md): transfers the
// canvas, reports its size and forwards keyboard, drag and wheel input. The worker sets
// document.documentElement.dataset.graphicsGame to "ready" or to the start error. In both modes
// globalThis.ultimaGraphicsStats() resolves the renderer statistics (fps, C# and encode time, GPU time with ?gpuTiming=1).
let worker = null;
let detach = null;
let statsId = 0;
const pendingStats = new Map();
const gpuTiming = new URLSearchParams(location.search).get('gpuTiming') === '1';
// ?at=<epoch ms> fixes the world instant the scene lights (captures and calibration).
const epoch = Number(new URLSearchParams(location.search).get('at')) || NaN;

// Main-thread mode: the Blazor page answers through its .NET reference and receives the decoded ground tiles.
import { tileSize } from './graphics-ground-tiles.js';
export { loadGroundTiles } from './graphics-ground-tiles.js';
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
export function start(canvas, page, host = false) {
    const off = canvas.transferControlToOffscreen();
    worker = new Worker(new URL('graphics-worker.js', import.meta.url), { type: 'module' });
    const size = () => ({ width: Math.max(1, canvas.clientWidth), height: Math.max(1, canvas.clientHeight), ratio: globalThis.devicePixelRatio || 1 });
    worker.addEventListener('message', (e) => {
        const msg = e.data || {};
        if (msg.type === 'ready') {
            document.documentElement.dataset.graphicsGame = 'ready';
            if (host) page?.invokeMethodAsync('Ready');
        }
        else if (msg.type === 'pose') page?.invokeMethodAsync('Pose', msg.pose[0], msg.pose[1], msg.pose[2]);
        else if (msg.type === 'worldOp' && host) page?.invokeMethodAsync('WorldCommand', JSON.parse(msg.json));
        else if (msg.type === 'answer') {
            pendingStats.get(msg.id)?.(JSON.parse(msg.json));
            pendingStats.delete(msg.id);
        }
        else if (msg.type === 'events' && host) {
            for (const event of JSON.parse(msg.json)) {
                if (event.status) page?.invokeMethodAsync('BackpackStatus', event.status);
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
    worker.postMessage({ type: 'init', canvas: off, size: size(), gpuTiming, epoch }, [off]);
    // Test hook: the same world updates the live session sends (kind: edits, placements, remotes).
    globalThis.ultimaGraphicsWorld = (kind, json) => worker?.postMessage({ type: 'world', kind, json });
    if (weatherPreference() !== 'clear') globalThis.ultimaGraphicsWorld('weather', weatherPreference());
    globalThis.ultimaGraphicsStats = () => new Promise((resolve) => {
        const id = ++statsId;
        pendingStats.set(id, resolve);
        worker?.postMessage({ type: 'stats', id });
    });
    const observer = new ResizeObserver(() => worker?.postMessage({ type: 'size', ...size() }));
    observer.observe(canvas);
    // Typing in a field of the page must not walk the character.
    const typing = (e) => !!e.target?.closest?.('input, textarea, select, [contenteditable]');
    const key = (down) => (e) => {
        if (host && down && !e.repeat && e.code === 'Escape') page?.invokeMethodAsync('Close');
        if (down && typing(e)) return;
        if (host && down && !e.repeat && e.code === 'KeyE') page?.invokeMethodAsync('Interact');
        if (host && down && !e.repeat && e.code === 'KeyV') world('view', '');
        if (!e.repeat || !down) worker?.postMessage({ type: 'key', code: e.code, down });
    };
    if (host && globalThis.game) {
        globalThis.game.renderHost = hostCall;
        globalThis.game.queryHost = hostQuery;
    }
    // A press and release without a drag is a click for the current tool (terrain and object modes).
    let pressed = null;
    const press = (e) => { pressed = { x: e.clientX, y: e.clientY }; };
    const release = (e) => {
        if (!host || !pressed || Math.hypot(e.clientX - pressed.x, e.clientY - pressed.y) > 4) return;
        const box = canvas.getBoundingClientRect();
        worker?.postMessage({ type: 'click', x: (e.clientX - box.left) / box.width, y: (e.clientY - box.top) / box.height, aspect: box.width / box.height });
    };
    canvas.addEventListener('pointerdown', press);
    canvas.addEventListener('pointerup', release);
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
        canvas.removeEventListener('pointerdown', press);
        canvas.removeEventListener('pointerup', release);
    };
}

// The renderer the deployment starts by default (index.html), for the game page to decide before it starts one.
export function defaultRenderer() {
    return document.querySelector('meta[name="ultima-renderer"]')?.content || 'babylon';
}

// The game page by its canvas id (Index with ?renderer=graphics).
export function startHost(canvasId, page) {
    start(document.getElementById(canvasId), page, true);
}

// Questions the page and the browser scenarios ask through window.game: the scene answers the ones it knows
// (GraphicsGameScene.Query) and null otherwise. Selecting a tool also sets the pointer.
function hostQuery(method, args) {
    if (method === 'build.mode') {
        const mode = args?.[0] || 'off';
        world('build', JSON.stringify({ mode, ...(args?.[1] ?? {}) }));
        const canvas = document.getElementById('game-canvas');
        if (canvas) canvas.style.cursor = mode !== 'off' ? 'crosshair' : '';
        return Promise.resolve(mode);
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
    else if (method === 'characterDialogueLine') world('speech', JSON.stringify(args));
    else if (method === 'resetPlayer') world('reset', '');
    else if (method === 'setCollectedResources') world('collected', JSON.stringify(args[0] ?? []));
    else if (method === 'input.cycleCameraView') world('view', '');
    // Automation: keys, camera nudges and clicks through the page's interface instead of the pointer.
    else if (method === 'input.key') worker?.postMessage({ type: 'key', code: args[0], down: !!args[1] });
    else if (method === 'input.camera') {
        if (args[0] || args[1]) worker?.postMessage({ type: 'drag', dx: args[0] || 0, dy: args[1] || 0 });
        if (args[2]) worker?.postMessage({ type: 'wheel', delta: args[2] });
    }
    else if (method === 'input.terrainClick') {
        const box = document.getElementById('game-canvas')?.getBoundingClientRect();
        if (box) worker?.postMessage({ type: 'click', x: args[0] / box.width, y: args[1] / box.height, aspect: box.width / box.height });
    }
    else if (method === 'syncWorldTime') world('time', String(args[0]));
    // Peer-to-peer players (net.js) are remote bodies like the live session's.
    else if (method === 'addRemote') world('remotes', JSON.stringify([{ op: 'add', id: 'p2p-' + args[0], name: args[1] }]));
    else if (method === 'removeRemote') world('remotes', JSON.stringify([{ op: 'remove', id: 'p2p-' + args[0] }]));
    else if (method === 'updateRemote') world('remotes', JSON.stringify([{ op: 'pose', id: 'p2p-' + args[0], x: args[1], z: args[2], yaw: args[3] }]));
}

// Live world updates (C# GraphicsWorldView) for the rendering worker: kind is edits, placements or remotes.
export function world(kind, json) {
    worker?.postMessage({ type: 'world', kind, json });
}

export function stop() {
    detach?.();
    worker?.terminate();
    worker = null;
}
