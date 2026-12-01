using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// Calibrates the Graphics lantern light against the Babylon.js game (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 4):
/// at night, from the spawn view, the mean luminance a lit lantern adds to the frame in each renderer. Both run on the
/// main thread with software rendering; ULTIMA_LAMP_SCALE sets the Graphics factor under test.
/// </summary>
internal static partial class LanternParity
{
    private static readonly DateTime Night = new(2026, 11, 24, 0, 30, 0, DateTimeKind.Utc);
    private const string Lantern = "[{\"asset\":\"prop.lantern\",\"uid\":\"calibration\",\"x\":0,\"z\":4,\"parameters\":{\"lightEnabled\":ENABLED}}]";

    internal static async Task RunAsync(IBrowser browser)
    {
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var scale = Environment.GetEnvironmentVariable("ULTIMA_LAMP_SCALE") ?? "1";
        // Software WebGPU frames do not reach Playwright screenshots, so each renderer can run in its own browser:
        // ULTIMA_LANTERN_RENDERER=babylon (software WebGL) or graphics (real GPU flags); both when unset.
        var only = Environment.GetEnvironmentVariable("ULTIMA_LANTERN_RENDERER");
        var babylon = only is null or "babylon" ? await BabylonDeltaAsync(browser) : null;
        var at = new DateTimeOffset(Night).ToUnixTimeMilliseconds();
        var graphics = only is null or "graphics"
            ? await GraphicsDeltaAsync(browser, new Uri(site, $"graphics-game?render=main&live=0&at={at}&lampScale={scale}"))
            : null;
        var suggested = babylon is not null && graphics is { Delta: > 0 }
            ? double.Parse(scale, System.Globalization.CultureInfo.InvariantCulture) * babylon.Delta / graphics.Delta : double.NaN;
        Log(new { scenario = "lantern-parity", scale, babylon = babylon?.ToString(), graphics = graphics?.ToString(), suggested = suggested.ToString("G4") });
        Check((babylon?.Delta ?? 1) > 0 && (graphics?.Delta ?? 1) > 0, "a lit lantern brightens the night frame", new { babylon, graphics });
    }

    private static async Task<Measure> BabylonDeltaAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
        await page.Clock.SetFixedTimeAsync(Night);
        await page.GotoAsync(GameUrl(forceWebGl: true));
        await WaitAsync(async () => (await ReadAsync<MapState?>(page, "() => window.game?.build?.state?.()"))?.Chunks >= 25,
            "the Babylon.js scene is ready", 90_000);
        var lit = await FrameAsync(page, browser, "() => game.setPlacements(" + Lantern.Replace("ENABLED", "1") + ")");
        var dark = await FrameAsync(page, browser, "() => game.setPlacements(" + Lantern.Replace("ENABLED", "0") + ")");
        await page.CloseAsync();
        return new(lit, dark);
    }

    private static async Task<Measure> GraphicsDeltaAsync(IBrowser browser, Uri url)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 540 } });
        await page.GotoAsync(url.AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => !!document.querySelector('output[data-graphics-game=main][data-ready]') && !!globalThis.ultimaGraphicsWorld"),
            "the Graphics scene is ready", 90_000);
        string Place(string enabled) => $"() => globalThis.ultimaGraphicsWorld('placements', {System.Text.Json.JsonSerializer.Serialize(Lantern.Replace("ENABLED", enabled))})";
        var lit = await FrameAsync(page, browser, Place("1"));
        var dark = await FrameAsync(page, browser, Place("0"));
        await page.CloseAsync();
        return new(lit, dark);
    }

    // Applies the change, lets a few frames draw and returns the mean luminance of a screenshot (0 to 1).
    private static async Task<double> FrameAsync(IPage page, IBrowser browser, string change)
    {
        await page.EvaluateAsync(change);
        await page.WaitForTimeoutAsync(2500);
        return await LuminanceAsync(page, browser, 0, 0, 1, 1);
    }

    // Mean luminance (0 to 1) of a screenshot region given as fractions of the viewport.
    internal static async Task<double> LuminanceAsync(IPage page, IBrowser browser, double left, double top, double right, double bottom)
    {
        var bytes = await page.ScreenshotAsync();
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_DIR") is { Length: > 0 } directory)
            await File.WriteAllBytesAsync(Path.Combine(directory, $"lantern-{page.Url.Contains("graphics-game") switch { true => "graphics", false => "babylon" }}-{Environment.TickCount64}.png"), bytes);
        var png = Convert.ToBase64String(bytes);
        var helper = await browser.NewPageAsync();
        var luminance = await helper.EvaluateAsync<double>("""
            async ({ png, left, top, right, bottom }) => {
                const bitmap = await createImageBitmap(await (await fetch('data:image/png;base64,' + png)).blob());
                const canvas = new OffscreenCanvas(bitmap.width, bitmap.height);
                const context = canvas.getContext('2d');
                context.drawImage(bitmap, 0, 0);
                const x = Math.floor(left * bitmap.width), y = Math.floor(top * bitmap.height);
                const data = context.getImageData(x, y, Math.ceil((right - left) * bitmap.width), Math.ceil((bottom - top) * bitmap.height)).data;
                let sum = 0;
                for (let i = 0; i < data.length; i += 4) sum += .2126 * data[i] + .7152 * data[i + 1] + .0722 * data[i + 2];
                return sum / (data.length / 4) / 255;
            }
            """, new { png, left, top, right, bottom });
        await helper.CloseAsync();
        return luminance;
    }
}
