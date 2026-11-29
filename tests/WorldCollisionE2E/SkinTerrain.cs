using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SkinTerrain
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var probe = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "skin-terrain-probe.js"));
        foreach (var custom in new[] { false, true })
        foreach (var skin in new[] { false, true })
        {
            await using var context = await browser.NewContextAsync(new()
            {
                ViewportSize = new() { Width = 700, Height = 480 }
            });
            var page = await context.NewPageAsync();
            var errors = TrackErrors(page);
            await ConfigureAsync(page, probe, custom);
            var url = new UriBuilder(GameUrl(forceWebGl: true));
            url.Path = url.Path.TrimEnd('/') + "/environments/";
            url.Query = url.Query.TrimStart('?') + "&id=office" + (skin ? "" : "&avatar=procedural");
            await page.GotoAsync(url.Uri.AbsoluteUri);
            var build = await CheckBuildAsync(page);
            await WaitAsync(async () =>
            {
                var status = await ReadAsync<JsonObject?>(page, "async () => await game.models.status()");
                Check(!skin || status?["skinPreview"]?.GetValue<string>() != "error", "The avatar asset failed to load.", status?["errors"]);
                return status?["loaded"]?.AsArray().Any(name => name!.GetValue<string>().StartsWith("character.villager v")) == true &&
                    (!skin || status["skinPreview"]?.GetValue<string>() == "ready");
            }, "The requested avatar did not load.");
            Check(await ReadAsync<string>(page, "() => game.mode") == Mode, "Unexpected renderer.");
            await page.Locator("#game-canvas").FocusAsync();
            var height = await RenderAsync<double>(page, "() => terrainProbe.stature()");
            Check(Math.Abs(height - (custom ? 1.9 : 1.75)) < .001, "Unexpected body profile height.", height);
            await RenderAsync<bool>(page, "() => { terrainProbe.start(); return true; }");
            await page.WaitForTimeoutAsync(150);
            await WalkAsync(page, "w", true);
            await page.WaitForTimeoutAsync(550);
            await WalkAsync(page, "s", false);
            await page.WaitForTimeoutAsync(550);
            var rows = await RenderAsync<double[][]>(page, "() => terrainProbe.finish()");
            Check(errors.IsEmpty, "Browser errors on the terrain route.", errors);
            Verify(rows, build, custom, skin);
        }
    }

    private static async Task WalkAsync(IPage page, string key, bool outbound)
    {
        await page.Keyboard.DownAsync(key);
        try
        {
            await WaitAsync(async () =>
            {
                var z = await RenderAsync<double>(page, "() => terrainProbe.z()");
                return outbound ? z >= 4.6 : z <= .2;
            }, $"Unable to complete the terrain route with {key}.", timeoutMs: 18_000, intervalMs: 50);
        }
        finally { await page.Keyboard.UpAsync(key); }
    }

    private static Task ConfigureAsync(IPage page, string probe, bool custom)
    {
        return Task.WhenAll(
            page.RouteAsync("**/environments.json*", async route =>
            {
                var response = await route.FetchAsync();
                var catalog = JsonNode.Parse(await response.TextAsync())!;
                catalog["environments"]!.AsArray().Single(env => env?["id"]?.GetValue<string>() == "office")!["scene"] =
                    JsonNode.Parse("""
                        {"camera":{"alpha":-1.57,"beta":1.25,"radius":3.4,"targetX":0,"targetY":0.6,"targetZ":0},
                         "background":"#B1C2CE","stations":[{"id":"route","name":"Terrain route"}],
                         "boxes":[{"x":0,"y":-0.1,"z":2.4,"width":4,"height":0.2,"depth":9,"color":"#52616E"},
                                  {"x":0,"y":0.06,"z":3.7,"width":2,"height":0.12,"depth":0.55,"color":"#916646","solid":true}],
                         "walk":{"x":0,"z":0,"yaw":0,"minX":-1.5,"maxX":1.5,"minZ":-0.5,"maxZ":5.3}}
                        """);
                if (custom)
                    catalog["playerBody"] = new JsonObject { ["height"] = 1.9, ["legRatio"] = .48, ["femurRatio"] = .53 };
                await route.FulfillAsync(new() { Response = response, Body = catalog.ToJsonString() });
            }),
            page.RouteAsync("**/js/game-core.js*", async route =>
            {
                var response = await route.FetchAsync();
                var source = await response.TextAsync();
                source = InsertAfter(source, "            terrain.ConfigureAuthoredScene(new Float64Array(bounds), new Float64Array(boxes), initialCamera.radius, stepSurfaceCount);",
                    probe);
                source = InsertAfter(source, "        rig.gaitWeight = weight;",
                    "if (root === player) globalThis.terrainProbe?.pose(frame[29], frame[34], frame[1]);");
                source = InsertAfter(source, "        framePerf(performance.now() - frameStart);",
                    "globalThis.terrainProbe?.sample(performance.now() - frameStart, frameStart === lastDrawAt ? drawDeltaMs : 0);");
                await route.FulfillAsync(new() { Response = response, Body = source });
            }));
    }

    private static string InsertAfter(string source, string anchor, string injection)
    {
        var start = source.IndexOf(anchor, StringComparison.Ordinal);
        Check(start >= 0, "Missing terrain observation point.", anchor);
        return source.Insert(start + anchor.Length, "\n" + injection + "\n");
    }
}
