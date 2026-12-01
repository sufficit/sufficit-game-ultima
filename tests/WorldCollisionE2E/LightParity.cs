using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// Calibrates the Graphics scene's sun and sky light against the Babylon.js game (docs/PLAN-GRAPHICS-RENDERER.md,
/// checkpoint 6): the mean luminance of the grass left of the path, away from the interface, at a summer noon and
/// at night. One renderer per browser (ULTIMA_LIGHT_RENDERER=babylon with software WebGL, graphics with a real GPU);
/// ULTIMA_LIGHT_SCALES="sun,hemisphere,environment,gamma" sets the Graphics mapping under test.
/// </summary>
internal static class LightParity
{
    private static readonly DateTime Day = new(2026, 6, 21, 12, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime Night = new(2026, 11, 24, 0, 30, 0, DateTimeKind.Utc);

    internal static async Task RunAsync(IBrowser browser)
    {
        var graphics = Environment.GetEnvironmentVariable("ULTIMA_LIGHT_RENDERER") == "graphics";
        var scales = Environment.GetEnvironmentVariable("ULTIMA_LIGHT_SCALES");
        var noon = await PatchAsync(browser, graphics, Day, scales);
        var night = await PatchAsync(browser, graphics, Night, scales);
        Check(noon > night && night >= 0, "noon is brighter than night on the ground patch", new { noon, night });
        Log(new { scenario = "light-parity", renderer = graphics ? "graphics" : "babylon", scales, noon, night });
    }

    private static async Task<double> PatchAsync(IBrowser browser, bool graphics, DateTime instant, string? scales)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
        if (graphics)
        {
            var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
            var at = new DateTimeOffset(instant).ToUnixTimeMilliseconds();
            await page.GotoAsync(new Uri(site, $"graphics-game?render=main&live=0&at={at}" + (scales is null ? "" : "&light=" + scales)).AbsoluteUri);
            await WaitAsync(() => page.EvaluateAsync<bool>("() => !!document.querySelector('output[data-graphics-game=main][data-ready]')"),
                "the Graphics scene is ready", 90_000);
        }
        else
        {
            await page.Clock.SetFixedTimeAsync(instant);
            await page.GotoAsync(GameUrl(forceWebGl: true));
            await WaitAsync(async () => (await ReadAsync<MapState?>(page, "() => window.game?.build?.state?.()"))?.Chunks >= 25,
                "the Babylon.js scene is ready", 90_000);
        }
        // Detailed ground textures and the sky sample settle within a few seconds.
        await page.WaitForTimeoutAsync(6000);
        var luminance = await LanternParity.LuminanceAsync(page, browser, .05, .40, .30, .80);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_DIR") is { Length: > 0 } directory)
            await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"light-{(graphics ? "graphics" : "babylon")}-{instant:HHmm}.png") });
        if (graphics)
        {
            // The sun disc follows the engine's sky: showing at noon, hidden at night.
            var stats = await page.EvaluateAsync<System.Text.Json.JsonElement>("() => globalThis.ultimaGraphicsStats()");
            Check(stats.GetProperty("sun").GetBoolean() == (instant == Day), "the sun disc shows by day only", new { instant, sun = stats.GetProperty("sun").ToString(), moon = stats.GetProperty("moon").ToString() });
        }
        await page.CloseAsync();
        return luminance;
    }
}
