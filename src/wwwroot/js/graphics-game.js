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

export function start(canvas, page) {
    const off = canvas.transferControlToOffscreen();
    worker = new Worker(new URL('graphics-worker.js', import.meta.url), { type: 'module' });
    const size = () => ({ width: Math.max(1, canvas.clientWidth), height: Math.max(1, canvas.clientHeight), ratio: globalThis.devicePixelRatio || 1 });
    worker.addEventListener('message', (e) => {
        const msg = e.data || {};
        if (msg.type === 'ready') document.documentElement.dataset.graphicsGame = 'ready';
        else if (msg.type === 'pose') page?.invokeMethodAsync('Pose', msg.pose[0], msg.pose[1], msg.pose[2]);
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

// Surface edits from the live session (C# GraphicsWorldView) for the rendering worker.
// Live world updates (C# GraphicsWorldView) for the rendering worker: kind is edits, placements or remotes.
export function world(kind, json) {
    worker?.postMessage({ type: 'world', kind, json });
}

export function stop() {
    detach?.();
    worker?.terminate();
    worker = null;
}
