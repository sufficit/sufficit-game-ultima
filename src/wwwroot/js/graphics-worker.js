// Rendering worker of the Sufficit.Graphics game scene (docs/PLAN-GRAPHICS-RENDERER.md). It boots the engine's .NET
// runtime (terrain-wasm), which creates the renderer on the transferred OffscreenCanvas through the library's worker
// host, then forwards size and input messages to the engine.
const engine = import('../terrain-wasm/host.js').then((module) => module.ready);
const hostModule = new URL('../terrain-wasm/_content/Sufficit.Graphics.WebGpu/sufficit-graphics-webgpu-host.js', self.location.href).href;
let exports = null;
// Edits that arrive before the engine starts are applied right after it.
let pendingEdits = null, pendingPlacements = null;

// The .NET bootstrap uses self.onmessage for its own helper worker, so this listener uses addEventListener.
self.addEventListener('message', async (e) => {
    const msg = e.data || {};
    if (msg.type === 'init') {
        try {
            const ready = await engine;
            await ready.StartGraphics(msg.canvas, hostModule, msg.size.width, msg.size.height, msg.size.ratio, !!msg.gpuTiming,
                new URL('../', self.location.href).href);
            exports = ready;
            if (pendingEdits !== null) ready.GraphicsEdits(pendingEdits);
            if (pendingPlacements !== null) ready.GraphicsPlacements(pendingPlacements);
            self.postMessage({ type: 'ready' });
            // The detailed ground follows once the tiles decode; the palette ground shows meanwhile.
            const { loadGroundTiles, tileSize } = await import('./graphics-ground-tiles.js');
            ready.GraphicsGroundTiles(await loadGroundTiles(new URL('../', self.location.href)), tileSize);
        } catch (error) {
            self.postMessage({ type: 'fatal', message: String(error?.message ?? error) });
        }
        return;
    }
    if (!exports) {
        if (msg.type === 'edits') pendingEdits = msg.json;
        else if (msg.type === 'placements') pendingPlacements = msg.json;
        return;
    }
    if (msg.type === 'stats') self.postMessage({ type: 'stats', id: msg.id, json: await exports.GraphicsStats() });
    else if (msg.type === 'edits') exports.GraphicsEdits(msg.json);
    else if (msg.type === 'placements') exports.GraphicsPlacements(msg.json);
    else if (msg.type === 'size') exports.ResizeGraphics(msg.width, msg.height, msg.ratio);
    else if (msg.type === 'key') exports.GraphicsKey(msg.code, msg.down);
    else if (msg.type === 'drag') exports.GraphicsDrag(msg.dx, msg.dy);
    else if (msg.type === 'wheel') exports.GraphicsWheel(msg.delta);
});
