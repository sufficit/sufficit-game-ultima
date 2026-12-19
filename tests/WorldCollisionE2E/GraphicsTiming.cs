using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// Measures the Sufficit.Graphics game scene (/graphics-game with ?gpuTiming=1) in the worker and on the main thread, and
/// the Babylon.js game on the main thread with its engine instrumentation, at the same viewport
/// (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 2). Needs a real GPU and Chromium WebGPU flags, for example
/// ULTIMA_CHROMIUM_ARGS="--enable-unsafe-webgpu --enable-features=Vulkan --use-angle=vulkan --enable-webgpu-developer-features".
/// </summary>
internal static partial class GraphicsTiming
{
    private const int Width = 1280, Height = 720, Samples = 10;

    internal static async Task RunAsync(IBrowser browser)
    {
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var worker = await GraphicsAsync(browser, new Uri(site, "graphics-game?gpuTiming=1"));
        var main = await GraphicsAsync(browser, new Uri(site, "graphics-game?gpuTiming=1&render=main"));
        var babylon = await BabylonAsync(browser, new Uri(site, "?live=0&rede=0&api=http%3A%2F%2F127.0.0.1%3A19999&render=main&gfx=padrao" + BabylonRenderer));
        Check(worker.Fps > 0 && main.Fps > 0 && babylon.Fps > 0, "the three paths draw frames", new { worker, main, babylon });
        Log(new { scenario = "graphics-timing", viewport = new[] { Width, Height }, worker, main, babylon });
    }

    private static async Task<Measure> GraphicsAsync(IBrowser browser, Uri url)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = Width, Height = Height } });
        var errors = TrackErrors(page);
        page.Console += (_, message) => { if (message.Type is "error" or "warning") errors.Enqueue(message.Text); };
        var started = DateTime.UtcNow;
        await page.GotoAsync(url.AbsoluteUri);
        try
        {
            await WaitAsync(async () => await page.EvaluateAsync<bool>("""
                () => document.documentElement.dataset.graphicsGame === 'ready' ||
                    !!document.querySelector('output[data-graphics-game=main][data-ready]')
                """), "the Graphics scene is ready", 60_000);
        }
        catch (InvalidOperationException)
        {
            var state = await page.EvaluateAsync<string?>("() => document.documentElement.dataset.graphicsGame ?? document.body.innerText.slice(0, 300)");
            throw new InvalidOperationException($"The Graphics scene did not start at {url}: {state}; {string.Join(" | ", errors)}");
        }
        var ready = (DateTime.UtcNow - started).TotalSeconds;
        Check(await page.EvaluateAsync<string?>("() => document.documentElement.dataset.graphicsGame ?? null") is null or "ready",
            "the Graphics scene starts", url);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => typeof globalThis.ultimaGraphicsStats === 'function'"),
            "the statistics probe is available");
        await page.WaitForTimeoutAsync(2000);
        var samples = new List<JsonElement>();
        for (var i = 0; i < Samples; i++)
        {
            samples.Add(await page.EvaluateAsync<JsonElement>("() => globalThis.ultimaGraphicsStats()"));
            await page.WaitForTimeoutAsync(500);
        }
        Check(errors.IsEmpty, "no page errors on the Graphics path", errors);
        await page.CloseAsync();
        return new Measure(url.Query.Contains("render=main") ? "graphics main" : "graphics worker", ready,
            Median(samples, "fps"), Median(samples, "csharpMs"), Median(samples, "encodeMs"), Median(samples, "gpuMs"),
            samples[^1].GetProperty("draws").GetInt32(), samples[^1].GetProperty("adapter").GetString(),
            samples[^1].GetProperty("passes").ToString());
    }

    private static double? Median(List<JsonElement> samples, string key)
    {
        var values = samples.Where(s => s.ValueKind == JsonValueKind.Object && s.TryGetProperty(key, out var v) && v.ValueKind == JsonValueKind.Number)
            .Select(s => s.GetProperty(key).GetDouble()).Order().ToArray();
        return values.Length == 0 ? null : values[values.Length / 2];
    }
}
