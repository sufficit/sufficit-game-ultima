using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// A new world opens on the base garden: every object is drawn, the ponds hold water, the koi swim and the lanterns
/// shine at night. Needs ULTIMA_SITE, ULTIMA_GARDEN_API (a server with an empty data folder) and WebGPU.
/// ULTIMA_CAPTURE_VIEWS names a folder for the day and night captures.
/// </summary>
internal static class BaseGardenView
{
    private static readonly (string Name, double X, double Z, double Yaw)[] Views =
        [("gate", 0, 13, Math.PI), ("pond-east", 3.5, -8, Math.PI / 2), ("pond-west", -3.5, -17, -Math.PI / 2), ("orchard", 3, -15, 2.4)];

    internal static async Task RunAsync(IBrowser browser)
    {
        var site = GuardianLiveModels.Loopback("ULTIMA_SITE");
        var api = GuardianLiveModels.Loopback("ULTIMA_GARDEN_API").AbsoluteUri.TrimEnd('/');
        using var client = new HttpClient();
        using var map = JsonDocument.Parse(await client.GetStringAsync(api + "/v1/game/map"));
        var placed = map.RootElement.GetProperty("placements").EnumerateArray()
            .Where(item => item.GetProperty("uid").GetString()!.StartsWith("base", StringComparison.Ordinal)).ToArray();
        int Count(string asset) => placed.Count(item => item.GetProperty("asset").GetString() == asset);
        Check(placed.Length > 0, "The server planted the base garden.");

        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 720 } });
        var page = await context.NewPageAsync();
        page.PageError += (_, error) => Console.WriteLine("page error: " + error);
        await page.GotoAsync(new Uri(site, "?renderer=graphics&rede=0&guardian=local&api=" + Uri.EscapeDataString(api)).AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => document.documentElement.dataset.graphicsGame === 'ready'"),
            "The Graphics scene starts.", 120_000);
        await WaitAsync(async () => (await StatsAsync()).GetProperty("placements").GetInt32() >= placed.Length, "Every object is drawn.", 90_000);

        var stats = await StatsAsync();
        Check(stats.GetProperty("water").GetInt32() >= 3, "The three ponds hold water.");
        Check(stats.GetProperty("carveRoofs").GetInt32() == 0, "The ponds are open to the sky.");
        var koi = placed.First(item => item.GetProperty("asset").GetString() == "fauna.koi").GetProperty("uid").GetString()!;
        const string position = "async uid => { const b = (await ultimaGraphicsStats()).placementBounds?.[uid]; return b ? [(b[0] + b[3]) / 2, (b[2] + b[5]) / 2] : null; }";
        var before = await page.EvaluateAsync<double[]?>(position, koi);
        for (var i = 0; i < 6; i++)
        {
            Console.WriteLine("KOI " + koi + " " + await page.EvaluateAsync<string>("async uid => { const s = await ultimaGraphicsStats(); return JSON.stringify({ box: s.placementBounds?.[uid], keys: Object.keys(s.placementBounds ?? {}).length, fps: s.fps, frames: s.frames, tick: s.tickFrames, placements: s.placements, visible: document.visibilityState }); }", koi));
            await Task.Delay(1500);
        }
        var after = await page.EvaluateAsync<double[]?>(position, koi);
        var swum = before is null || after is null ? 0 : double.Hypot(after[0] - before[0], after[1] - before[1]);
        Check(swum is > .05 and < 1.6, "The koi swim around their place.", swum);

        foreach (var (moment, hour) in new[] { ("day", 15), ("night", 3) })
        {
            var epoch = new DateTimeOffset(2026, 12, 21, hour, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
            await page.EvaluateAsync("epoch => ultimaGraphicsWorld('time', String(epoch))", epoch);
            foreach (var (name, x, z, ry) in Views)
            {
                await page.EvaluateAsync("json => ultimaGraphicsWorld('spawn', json)", JsonSerializer.Serialize(new { x, z, ry }));
                await Task.Delay(3000);
                if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } directory)
                    await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"garden-{moment}-{name}.png") });
            }
            stats = await StatsAsync();
            Log(new { moment, sun = stats.GetProperty("sceneSun").GetDouble(), fps = stats.TryGetProperty("fps", out var fps) ? fps.ToString() : null });
        }
        Log(new { baseGarden = true, objects = placed.Length, koi = Count("fauna.koi"), lanterns = Count("prop.lantern"), swum });

        async Task<JsonElement> StatsAsync() =>
            JsonDocument.Parse(await page.EvaluateAsync<string>("async () => JSON.stringify(await ultimaGraphicsStats())")).RootElement;
    }
}
