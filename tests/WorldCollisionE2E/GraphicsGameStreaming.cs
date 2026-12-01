using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The Sufficit.Graphics game scene (/graphics-game) streams the terrain window with the player: walking past a chunk edge
/// builds the chunks ahead and releases the ones left behind (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 3). Runs in the
/// worker or, with ULTIMA_MODE=main, on the main thread. Needs Chromium WebGPU flags (see GraphicsTiming).
/// </summary>
internal static class GraphicsGameStreaming
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1100, Height = 700 } });
        var errors = TrackErrors(page);
        await page.GotoAsync(new Uri(site, MainThread ? "graphics-game?render=main" : "graphics-game").AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("""
            () => document.documentElement.dataset.graphicsGame === 'ready' ||
                !!document.querySelector('output[data-graphics-game=main][data-ready]')
            """), "the Graphics scene is ready", 60_000);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => typeof globalThis.ultimaGraphicsStats === 'function'"),
            "the statistics probe is available");
        var start = await StatsAsync(page);
        Check(start.GetProperty("chunks").GetInt32() == 25, "the first frame has the 5 by 5 terrain window", start.ToString());
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE") is { Length: > 0 } capture)
            await page.ScreenshotAsync(new() { Path = capture });

        await page.Locator(MainThread ? "div[tabindex]" : "canvas[data-graphics-game]").FocusAsync();
        await page.Keyboard.DownAsync("ShiftLeft");
        await page.Keyboard.DownAsync("KeyW");
        JsonElement moved = default;
        try
        {
            await WaitAsync(async () => Travelled(start, moved = await StatsAsync(page)) > 40,
                "the player walks across a chunk edge", 30_000);
        }
        finally
        {
            await page.Keyboard.UpAsync("KeyW");
            await page.Keyboard.UpAsync("ShiftLeft");
        }
        await page.WaitForTimeoutAsync(1000);
        var settled = await StatsAsync(page);
        var chunks = settled.GetProperty("chunks").GetInt32();
        Check(chunks is >= 25 and <= 49, "the window follows the player and drops chunks left behind", settled.ToString());
        Check(errors.IsEmpty, "no page errors while streaming", errors);
        Log(new { scenario = "graphics-game", mode = Mode, start = start.ToString(), moved = moved.ToString(), settled = settled.ToString() });
    }

    private static Task<JsonElement> StatsAsync(IPage page) => page.EvaluateAsync<JsonElement>("() => globalThis.ultimaGraphicsStats()");

    private static double Travelled(JsonElement from, JsonElement to)
    {
        if (to.ValueKind != JsonValueKind.Object) return 0;
        var a = from.GetProperty("player");
        var b = to.GetProperty("player");
        return Math.Sqrt(Math.Pow(b[0].GetDouble() - a[0].GetDouble(), 2) + Math.Pow(b[1].GetDouble() - a[1].GetDouble(), 2));
    }
}
