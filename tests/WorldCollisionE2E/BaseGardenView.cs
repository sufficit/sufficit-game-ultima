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
        [("gate", 0, 1, 0), ("pond-east", 9.5, -14, 0), ("pond-west", -9.5, -23, 0), ("orchard", 9.5, -26, 0), ("pagoda", 0, -20, Math.PI), ("ipe-yellow", 9, -11, 0), ("ipe-pink", -15, -15, 0)];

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
        await page.GotoAsync(new Uri(site, "?renderer=graphics&gpuTiming=1&rede=0&guardian=local&api=" + Uri.EscapeDataString(api)).AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => document.documentElement.dataset.graphicsGame === 'ready'"),
            "The Graphics scene starts.", 120_000);
        await WaitAsync(async () => (await StatsAsync()).GetProperty("placements").GetInt32() >= placed.Length, "Every object is drawn.", 90_000);

        var stats = await StatsAsync();
        Check(stats.GetProperty("water").GetInt32() >= 2, "The two ponds hold water.");
        await WaitAsync(async () => await StatsAsync() is var s && s.GetProperty("fallingFlowers").GetInt32() > 10 && s.GetProperty("groundFlowers").GetInt32() > 1000,
            "The ipes shed flowers and the ground is covered with them.", 30_000);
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
                // Measure play, not loading: wait for the grass around the new place, then count rebuilds while standing still.
                await Task.Delay(1000);
                for (var i = 0; i < 90 && (await StatsAsync()).GetProperty("grassPending").GetBoolean(); i++) await Task.Delay(500);
                await Task.Delay(3000);
                var settled = await StatsAsync();
                await Task.Delay(4000);
                var later = await StatsAsync();
                Console.WriteLine($"SETTLED {moment}-{name} pending {later.GetProperty("grassPending")} rebuilds {settled.GetProperty("rebuilds")} -> {later.GetProperty("rebuilds")} frames {settled.GetProperty("frameTotal")} -> {later.GetProperty("frameTotal")} coverPeak {later.GetProperty("coverPeak")}");
                Console.WriteLine("PERF " + moment + "-" + name + " " + await page.EvaluateAsync<string>("async () => { const s = await ultimaGraphicsStats(); return JSON.stringify(Object.fromEntries(['adapter','fps','frameP95Ms','draws','csharpMs','advanceMs','advance','build','encodeMs','gpuMs','passes','pixelRatio','sampleCount','rebuilds','rebuildMs','wait'].map(k => [k, s[k]]))); }"));
                if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } directory)
                    await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"garden-{moment}-{name}.png") });
            }
            stats = await StatsAsync();
            Check(stats.GetProperty("litLanterns").GetInt32() == Count("prop.stone-lantern"), "Every stone lantern gives light.");
            Log(new { moment, sun = stats.GetProperty("sceneSun").GetDouble(), fps = stats.TryGetProperty("fps", out var fps) ? fps.ToString() : null,
                falling = stats.GetProperty("fallingFlowers").GetInt32(), ground = stats.GetProperty("groundFlowers").GetInt32() });
        }
        // The outdoor camera starts looking at +Z, so W walks that way: the gate lets the player through; piers, trunks and pagodas do not.
        var gate = await WalkAsync("prop.moon-gate");
        Log(new { walk = "prop.moon-gate", gate.Nearest, gate.EndZ });
        Check(gate.EndZ > 1, "The player walks through the gate.", gate);
        foreach (var asset in new[] { "prop.gate-pier", "flora.peach", "flora.ipe-yellow", "prop.pagoda" })
        {
            var solid = await WalkAsync(asset);
            Log(new { walk = asset, solid.Nearest, solid.EndZ });
            // A round trunk may turn the player aside: then the walk ends behind it without ever entering the trunk.
            Check((solid.EndZ < -.15 || solid.Nearest > .5) && solid.Nearest < 2.5, $"{asset} stops the player.", solid);
        }

        // Starts 3 m on the -Z side of the last object of this kind and walks at it. EndZ is relative to the object.
        async Task<(double Nearest, double EndZ)> WalkAsync(string asset)
        {
            var target = placed.Last(item => item.GetProperty("asset").GetString() == asset);
            var (tx, tz) = (target.GetProperty("x").GetDouble(), target.GetProperty("z").GetDouble());
            await page.EvaluateAsync("json => ultimaGraphicsWorld('spawn', json)", JsonSerializer.Serialize(new { x = tx, z = tz - 3, ry = 0 }));
            await Task.Delay(1500);
            await page.Locator("#game-canvas").FocusAsync();
            var (nearest, endZ) = (double.PositiveInfinity, -3d);
            await page.Keyboard.DownAsync("KeyW");
            try
            {
                for (var i = 0; i < 80 && endZ < 1.5; i++)
                {
                    await Task.Delay(100);
                    var player = (await StatsAsync()).GetProperty("player");
                    endZ = player[1].GetDouble() - tz;
                    nearest = Math.Min(nearest, double.Hypot(player[0].GetDouble() - tx, endZ));
                }
            }
            finally { await page.Keyboard.UpAsync("KeyW"); }
            return (nearest, endZ);
        }
        Log(new { baseGarden = true, objects = placed.Length, koi = Count("fauna.koi"), lanterns = Count("prop.stone-lantern"), swum });

        async Task<JsonElement> StatsAsync() =>
            JsonDocument.Parse(await page.EvaluateAsync<string>("async () => JSON.stringify(await ultimaGraphicsStats())")).RootElement;
    }
}
