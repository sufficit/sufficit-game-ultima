// Page side of the Sufficit.Graphics game scene in a dedicated worker (docs/PLAN-GRAPHICS-RENDERER.md): transfers the
// canvas, reports its size and forwards keyboard, drag and wheel input. The worker sets
// document.documentElement.dataset.graphicsGame to "ready" or to the start error.
let worker = null;
let detach = null;

export function start(canvas) {
    const off = canvas.transferControlToOffscreen();
    worker = new Worker(new URL('graphics-worker.js', import.meta.url), { type: 'module' });
    const size = () => ({ width: Math.max(1, canvas.clientWidth), height: Math.max(1, canvas.clientHeight), ratio: globalThis.devicePixelRatio || 1 });
    worker.addEventListener('message', (e) => {
        const msg = e.data || {};
        if (msg.type === 'ready') document.documentElement.dataset.graphicsGame = 'ready';
        else if (msg.type === 'fatal') document.documentElement.dataset.graphicsGame = 'error: ' + msg.message;
    });
    worker.postMessage({ type: 'init', canvas: off, size: size() }, [off]);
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

export function stop() {
    detach?.();
    worker?.terminate();
    worker = null;
}
