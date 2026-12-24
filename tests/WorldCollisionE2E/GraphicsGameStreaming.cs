using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The Sufficit.Graphics game scene (/graphics-game) streams the terrain window with the player: walking past a chunk edge
/// builds the chunks ahead and releases the ones left behind (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 3). Runs in the
/// worker or, with ULTIMA_MODE=main, on the main thread. Needs Chromium WebGPU flags (see GraphicsTiming).
/// </summary>
internal static partial class GraphicsGameStreaming
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1100, Height = 700 } });
        var errors = TrackErrors(page);
        page.Context.Request += (_, request) =>
        {
            if (Uri.TryCreate(request.Url, UriKind.Absolute, out var uri) &&
                Path.GetFileName(uri.AbsolutePath) is "game-core.js" or "game-worker.js" or "babylon.js")
                errors.Enqueue($"Graphics requested a legacy scene dependency: {uri.AbsolutePath}");
        };
        // The WebGPU executor reports failed frames to the console and continues with a full packet.
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && message.Text.Contains("IndexOutOfRangeException", StringComparison.Ordinal))
                errors.Enqueue(message.Text);
        };
        // With a loopback server the page joins the live session, so world edits reach the Graphics scene.
        var api = Environment.GetEnvironmentVariable("ULTIMA_API");
        var query = (MainThread ? "render=main" : "") + (api is { Length: > 0 } ? (MainThread ? "&" : "") + "api=" + Uri.EscapeDataString(api) : "");
        await page.GotoAsync(new Uri(site, "graphics-game" + (query.Length > 0 ? "?" + query : "")).AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("""
            () => document.documentElement.dataset.graphicsGame === 'ready' ||
                !!document.querySelector('output[data-graphics-game=main][data-ready]')
            """), "the Graphics scene is ready", 60_000);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => typeof globalThis.ultimaGraphicsStats === 'function'"),
            "the statistics probe is available");
        // The first map from the live session may rebuild edited chunks, so wait for the full window.
        JsonElement start = default;
        await WaitAsync(async () => (start = await StatsAsync(page)).GetProperty("chunks").GetInt32() == 25,
            "the 5 by 5 terrain window is complete", 30_000);
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("lawn").GetInt32() > 0,
            "the authored lawn appears in the starting garden", 60_000);

        await page.Locator(MainThread ? "div[tabindex]" : "canvas[data-graphics-game]").FocusAsync();
        await page.Keyboard.DownAsync("ShiftLeft");
        await page.Keyboard.DownAsync("KeyW");
        JsonElement moved = default;
        try
        {
            // A player left by an earlier run on the same server may stand on the path: bodies collide, so a stalled
            // walk steps aside before going on.
            var last = 0.0;
            await WaitAsync(async () =>
            {
                var travelled = Travelled(start, moved = await StatsAsync(page));
                if (travelled > 1 && travelled - last < .05)
                {
                    await page.Keyboard.DownAsync("KeyD");
                    await page.WaitForTimeoutAsync(700);
                    await page.Keyboard.UpAsync("KeyD");
                }
                last = travelled;
                return travelled > 40;
            }, "the player walks across a chunk edge", 60_000);
        }
        catch
        {
            Console.WriteLine($"DIAG walk start={start.GetProperty("player")} now={moved.GetProperty("player")} remotes={moved.GetProperty("remotes")} gait={moved.GetProperty("gait")} fps={moved.GetProperty("fps")}");
            throw;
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
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE") is { Length: > 0 } capture)
            await page.ScreenshotAsync(new() { Path = capture });
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("scenery").GetInt32() >= 520,
            "the garden scenery, pines and boulders are scattered", 90_000);
        try
        {
            await WaitAsync(async () => (await StatsAsync(page)).GetProperty("grass").GetInt32() >= 8,
                "grass tiles grow around the player", 60_000);
        }
        catch
        {
            Console.WriteLine("DIAG " + (await StatsAsync(page)).ToString() + " ERRORS " + string.Join(" | ", errors));
            throw;
        }
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("characters").GetInt32() >= 3,
            "the player, the Guardian and the companion have bodies from the model descriptors", 30_000);
        Check((await StatsAsync(page)).GetProperty("anatomy").GetBoolean(), "the player's rig follows the anatomy packet", "");
        var companion = (await StatsAsync(page)).GetProperty("wanderer");
        await WaitAsync(async () =>
        {
            var now = (await StatsAsync(page)).GetProperty("wanderer");
            return Math.Abs(now[0].GetDouble() - companion[0].GetDouble()) + Math.Abs(now[1].GetDouble() - companion[1].GetDouble()) > .2;
        }, "the companion patrols", 20_000);
        await page.Keyboard.DownAsync("KeyS");
        try
        {
            await WaitAsync(async () => (await StatsAsync(page)).GetProperty("gait").GetDouble() > .3, "the player's body walks", 10_000);
            if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_WALK") is { Length: > 0 } walk) await page.ScreenshotAsync(new() { Path = walk });
        }
        finally
        {
            await page.Keyboard.UpAsync("KeyS");
        }
        await CheckWeatherAsync(page);
        await CheckCarveAsync(page);
        await CheckMapMarksAsync(page);
        await CheckTintAsync(page);
        await CheckCollectedAsync(page);
        if (api is { Length: > 0 }) await CheckLiveEditAsync(page, new Uri(api));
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