using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GraphicsGameStreaming
{
    // Heavy rain raises the rain level, thickens the fog and wets the ground; clear weather returns.
    private static async Task CheckWeatherAsync(IPage page)
    {
        var clear = (await StatsAsync(page)).GetProperty("weather");
        var clearFog = clear.GetProperty("fog").GetDouble();
        Check(clear.GetProperty("rain").GetDouble() == 0 && clearFog > 0, "clear weather has haze and no rain", clear.ToString());
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('weather', 'heavy-rain')");
        await WaitAsync(async () =>
        {
            var weather = (await StatsAsync(page)).GetProperty("weather");
            return weather.GetProperty("rain").GetDouble() >= 1 && weather.GetProperty("fog").GetDouble() > clearFog * 2 &&
                weather.GetProperty("wetness").GetDouble() > 0 && weather.GetProperty("wind").GetDouble() > clear.GetProperty("wind").GetDouble();
        }, "heavy rain brings rain, fog, wind and wet ground", 15_000);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_RAIN") is { Length: > 0 } capture)
        {
            await page.WaitForTimeoutAsync(1500);
            await page.ScreenshotAsync(new() { Path = capture });
        }
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('weather', 'clear')");
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("weather").GetProperty("rain").GetDouble() == 0,
            "clear weather stops the rain", 15_000);
    }

    // Map cells and running jobs follow the server's lists; an unknown cell type draws nothing.
    private static async Task CheckMapMarksAsync(IPage page)
    {
        async Task SendAsync(string kind, string json, int tiles, int jobs, string what)
        {
            await page.EvaluateAsync("([kind, json]) => globalThis.ultimaGraphicsWorld(kind, json)", new[] { kind, json });
            await WaitAsync(async () =>
            {
                var stats = await StatsAsync(page);
                return stats.GetProperty("mapTiles").GetInt32() == tiles && stats.GetProperty("mapJobs").GetInt32() == jobs;
            }, what, 15_000);
        }
        await SendAsync("tiles", """{"1,1":{"type":"path"},"-2,3":{"type":"pit"},"4,4":{"type":"invalid"}}""", 2, 0, "known map cells gain a disc");
        await SendAsync("jobs", """[{"id":"job-check","cx":2,"cz":1,"ownerName":"José","progress":0.25}]""", 2, 1, "a running job gains its ring");
        await SendAsync("jobs", "[]", 2, 0, "a finished job loses its ring");
        await SendAsync("tiles", "{}", 0, 0, "cells that left the map lose their disc");
    }

    // A carve hides the scattered scenery inside it and gives it back when the excavation leaves the journal.
    private static async Task CheckCarveAsync(IPage page)
    {
        var first = (await StatsAsync(page)).GetProperty("scatter").GetProperty("prop.log");
        var carve = System.Text.Json.JsonSerializer.Serialize(new[] { new { kind = "carve", x = first[0].GetDouble(), z = first[2].GetDouble(), r = 3, y0 = -2, y1 = 2 } });
        await page.EvaluateAsync("json => globalThis.ultimaGraphicsWorld('edits', json)", carve);
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("sceneryCut").GetInt32() >= 1, "a carve hides the scenery inside it", 15_000);
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('edits', '[]')");
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("sceneryCut").GetInt32() == 0, "the scenery returns without the carve", 15_000);

        // Only an excavation below all the ground around it gains a rock roof, which leaves with it.
        var deep = System.Text.Json.JsonSerializer.Serialize(new[]
        {
            new { kind = "carve", x = first[0].GetDouble(), z = first[2].GetDouble(), r = 2, y0 = first[1].GetDouble() - 8, y1 = first[1].GetDouble() - 5, rev = "roof-check" },
            new { kind = "carve", x = first[0].GetDouble() + 12, z = first[2].GetDouble(), r = 2, y0 = first[1].GetDouble() - 2, y1 = first[1].GetDouble() + 20, rev = "open-check" },
        });
        await page.EvaluateAsync("json => globalThis.ultimaGraphicsWorld('edits', json)", deep);
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("carveRoofs").GetInt32() == 1, "only the closed excavation gains a rock roof", 15_000);
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('edits', '[]')");
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("carveRoofs").GetInt32() == 0, "the rock roof leaves with its excavation", 15_000);
    }

    // A placement with a tint parameter draws with a tinted copy of the asset's materials.
    private static async Task CheckTintAsync(IPage page)
    {
        var player = (await StatsAsync(page)).GetProperty("player");
        var placement = System.Text.Json.JsonSerializer.Serialize(new[]
        {
            new { uid = "tint-check", asset = "scenery.bush", x = player[0].GetDouble() + 2, z = player[1].GetDouble(), parameters = new { tintRgb = 0xff2020 } },
        });
        await page.EvaluateAsync("json => globalThis.ultimaGraphicsWorld('placements', json)", placement);
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("tinted").GetInt32() >= 1, "a tinted placement gets its own materials", 20_000);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_TINT") is { Length: > 0 } capture)
        {
            await page.WaitForTimeoutAsync(1000);
            await page.ScreenshotAsync(new() { Path = capture });
        }
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('placements', '[]')");
    }

    // A collected scattered object leaves the scene by its resource id.
    private static async Task CheckCollectedAsync(IPage page)
    {
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('collected', JSON.stringify([{ id: 'catalog:glb-prop.log:0', kind: 'object' }, { id: 'pine:3', kind: 'object' }]))");
        await WaitAsync(async () =>
        {
            var stats = await StatsAsync(page);
            return stats.GetProperty("collected").GetInt32() == 2 && stats.GetProperty("sceneryCut").GetInt32() == 2;
        }, "collected objects leave the scene", 15_000);
        // A collected placement is not drawn while the map still lists it.
        var player = (await StatsAsync(page)).GetProperty("player");
        var placement = System.Text.Json.JsonSerializer.Serialize(new[] { new { uid = "collect-check", asset = "scenery.bush", x = player[0].GetDouble() + 2, z = player[1].GetDouble() } });
        await page.EvaluateAsync("json => globalThis.ultimaGraphicsWorld('placements', json)", placement);
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("placements").GetInt32() == 1, "the placement to collect is drawn", 20_000);
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('collected', JSON.stringify([{ id: 'placed:collect-check', kind: 'object' }]))");
        await WaitAsync(async () => (await StatsAsync(page)).GetProperty("placementsHidden").GetInt32() == 1, "a collected placement is hidden", 15_000);
        await page.EvaluateAsync("() => globalThis.ultimaGraphicsWorld('placements', '[]')");
    }
}
