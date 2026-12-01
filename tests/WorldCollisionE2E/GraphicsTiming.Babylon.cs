using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GraphicsTiming
{
    // Babylon.js reports GPU frame time through EngineInstrumentation (timestamp queries on WebGPU) in nanoseconds and the
    // CPU frame time through SceneInstrumentation in milliseconds.
    private static async Task<Measure> BabylonAsync(IBrowser browser, Uri url)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height } });
        var started = DateTime.UtcNow;
        await page.GotoAsync(url.AbsoluteUri);
        await WaitAsync(async () => (await ReadAsync<MapState?>(page, "() => window.game?.build?.state?.()"))?.Chunks >= 25,
            "the Babylon.js scene is ready", 60_000);
        var ready = (DateTime.UtcNow - started).TotalSeconds;
        await page.EvaluateAsync("""
            () => {
                const engine = BABYLON.EngineStore.LastCreatedEngine, scene = BABYLON.EngineStore.LastCreatedScene;
                const gpu = new BABYLON.EngineInstrumentation(engine);
                gpu.captureGPUFrameTime = true;
                const cpu = new BABYLON.SceneInstrumentation(scene);
                cpu.captureFrameTime = true;
                globalThis.babylonTiming = { gpu, cpu, engine, scene };
            }
            """);
        await page.WaitForTimeoutAsync(2000);
        var samples = new List<JsonElement>();
        for (var i = 0; i < Samples; i++)
        {
            samples.Add(await page.EvaluateAsync<JsonElement>("""
                () => {
                    const { gpu, cpu, engine, scene } = globalThis.babylonTiming;
                    const gpuNs = gpu.gpuFrameTimeCounter.lastSecAverage;
                    return { fps: engine.getFps(), csharpMs: null, encodeMs: cpu.frameTimeCounter.lastSecAverage,
                        gpuMs: gpuNs > 0 ? gpuNs / 1e6 : null, draws: scene.getActiveMeshes().length,
                        adapter: engine.isWebGPU ? 'WebGPU' : 'WebGL ' + engine.webGLVersion };
                }
                """));
            await page.WaitForTimeoutAsync(500);
        }
        await page.CloseAsync();
        return new Measure("babylon main", ready, Median(samples, "fps"), null, Median(samples, "encodeMs"), Median(samples, "gpuMs"),
            samples[^1].GetProperty("draws").GetInt32(), samples[^1].GetProperty("adapter").GetString(), null);
    }
}
