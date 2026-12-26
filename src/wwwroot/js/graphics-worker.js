// Rendering worker of the Sufficit.Graphics game scene (docs/PLAN-GRAPHICS-RENDERER.md). It boots the engine's .NET
// runtime (terrain-wasm), which creates the renderer on the transferred OffscreenCanvas through the library's worker
// host, then forwards size and input messages to the engine.
const engine = import('../terrain-wasm/host.js').then((module) => module.ready);
const hostModule = new URL('../terrain-wasm/_content/Sufficit.Graphics.WebGpu/sufficit-graphics-webgpu-host.js', self.location.href).href;
let exports = null;
// World updates that arrive before the engine starts are applied right after it, in order.
const pendingWorld = [];

// The device pixel ratio the scene draws at, by the engine's rule for the page's CSS size, its native ratio and the
// scene's scale (0: automatic). A page without the scale sends the final ratio alone, and an engine cached from the
// previous build has no rule: both keep the ratio the page sent.
const sceneRatio = (runtime, size) => typeof size.scale !== 'number' ? size.ratio : runtime.GraphicsPixelRatio
    ? runtime.GraphicsPixelRatio(size.width, size.height, size.ratio, size.scale) : size.ratio * (size.scale || 1);

// The .NET bootstrap uses self.onmessage for its own helper worker, so this listener uses addEventListener.
self.addEventListener('message', async (e) => {
    const msg = e.data || {};
    if (msg.type === 'init') {
        try {
            const ready = await engine;
            await ready.StartGraphics(msg.canvas, hostModule, msg.size.width, msg.size.height, sceneRatio(ready, msg.size), !!msg.gpuTiming,
                new URL('../', self.location.href).href, msg.epoch ?? NaN, msg.authoredScene ?? '', msg.profile ?? '',
                msg.lampScale ?? NaN, msg.lampDayRatio ?? NaN, msg.features ?? 1535, msg.mechanics ?? '', msg.terrain ?? '', msg.content ?? '');
            exports = ready;
            for (const { kind, json } of pendingWorld.splice(0)) await ready.GraphicsWorld(kind, json);
            self.postMessage({ type: 'ready' });
            // The live session reports the player's pose; the page throttles what reaches the server.
            setInterval(() => {
                const pose = ready.GraphicsPose();
                if (pose.length) self.postMessage({ type: 'pose', pose: Array.from(pose) });
                const tick = ready.GraphicsTick();
                if (tick.length) self.postMessage({ type: 'tick', tick: Array.from(tick) });
                const hud = ready.GraphicsHud();
                if (hud) self.postMessage({ type: 'hud', json: hud });
                const events = ready.GraphicsEvents();
                if (events) self.postMessage({ type: 'events', json: events });
            }, 200);
            // The push gauge follows the hands along the load, so it is read more often; an empty one is sent once.
            let gauged = false;
            setInterval(() => {
                const gauge = ready.GraphicsPushGauge?.() ?? [];
                if (gauge.length || gauged) self.postMessage({ type: 'pushGauge', gauge: Array.from(gauge) });
                gauged = gauge.length > 0;
            }, 50);
            if (msg.authoredScene) return;
            // The detailed ground follows once the tiles decode; the palette ground shows meanwhile.
            const { loadGroundTiles, tileSize } = await import('./graphics-ground-tiles.js');
            ready.GraphicsGroundTiles(await loadGroundTiles(new URL('../', self.location.href)), tileSize);
            const { loadEyeImage } = await import('./graphics-eye-image.js');
            ready.GraphicsEyeImage(await loadEyeImage(new URL('../', self.location.href)));
        } catch (error) {
            self.postMessage({ type: 'fatal', message: String(error?.message ?? error) });
        }
        return;
    }
    if (!exports) {
        if (msg.type === 'world') pendingWorld.push(msg);
        // Questions asked before the scene exists are answered with nothing, so the page never waits forever.
        else if (msg.type === 'query') self.postMessage({ type: 'answer', id: msg.id, json: msg.method === 'glb.register' || msg.method === 'glb.scatter' ? 'false' : 'null' });
        else if (msg.type === 'settings') self.postMessage({ type: 'answer', id: msg.id, json: 'false' });
        else if (msg.type === 'stats') self.postMessage({ type: 'stats', id: msg.id, json: null });
        return;
    }
    if (msg.type === 'stats') self.postMessage({ type: 'stats', id: msg.id, json: await exports.GraphicsStats() });
    else if (msg.type === 'world') exports.GraphicsWorld(msg.kind, msg.json);
    else if (msg.type === 'settings') {
        const applied = exports.ApplyGraphicsOptions(...msg.levels);
        self.postMessage({ type: 'answer', id: msg.id, json: JSON.stringify(applied) });
    }
    else if (msg.type === 'size') exports.ResizeGraphics(msg.width, msg.height, sceneRatio(exports, msg));
    else if (msg.type === 'key') exports.GraphicsKey(msg.code, msg.down);
    else if (msg.type === 'drag') exports.GraphicsDrag(msg.dx, msg.dy);
    else if (msg.type === 'wheel') exports.GraphicsWheel(msg.delta);
    else if (msg.type === 'query' && msg.method === 'glb.register') {
        const [id, bytes, options] = msg.args;
        let registered = false;
        try { registered = await exports.GraphicsRegisterAsset(id, bytes, options?.scaleM || 1); }
        catch (error) { console.warn('[oficina]', id, error.message); }
        self.postMessage({ type: 'answer', id: msg.id, json: JSON.stringify(registered) });
    }
    else if (msg.type === 'query') self.postMessage({ type: 'answer', id: msg.id, json: exports.GraphicsQuery(msg.method, JSON.stringify(msg.args ?? [])) });
    else if (msg.type === 'input') exports.GraphicsInput(msg.method, JSON.stringify(msg.args ?? []));
    else if (msg.type === 'hover') exports.GraphicsHover(msg.x, msg.y, msg.aspect);
    else if (msg.type === 'click') {
        const op = exports.GraphicsClick(msg.x, msg.y, msg.aspect);
        if (op) self.postMessage({ type: 'worldOp', json: op });
    }
});
