using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static class ContactPivot
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var fixture = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "contact-pivot-probe.js"));
        foreach (var side in new[] { -1, 0, 1 })
        {
            var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1120, Height = 780 } });
            try { await ReplayAsync(page, fixture, side); }
            finally { await page.CloseAsync(); }
        }
    }

    private static async Task ReplayAsync(IPage page, string fixture, int side)
    {
        var errors = TrackErrors(page);
        await page.RouteAsync("**/js/game-core.js*", async route =>
        {
            var response = await route.FetchAsync();
            var body = (await response.TextAsync()).Replace("    const api = {", fixture + "\n    const api = {")
                .Replace("const travelled = movePlayer(delta, inputFrame);",
                    "const movementStart = performance.now(); const travelled = movePlayer(delta, inputFrame); pivotReplay.afterMove(performance.now()-movementStart);")
                .Replace("palmContact.update(playerRig, gardenCarry.groundLoad());", """
                    palmContact.update(playerRig, gardenCarry.groundLoad());
                    const residuals = palmContact.errors();
                    if (residuals) {
                        pivotReplay.palmMax = Math.max(pivotReplay.palmMax, ...residuals);
                        pivotReplay.palmSamples++;
                    }
                    """)
                .Replace("lastDrawAt = frameStart;", "if (pivotReplay.frames && drawDeltaMs > 0) pivotReplay.draws.push(drawDeltaMs); lastDrawAt = frameStart;");
            await route.FulfillAsync(new() { Response = response, Body = body });
        });
        await page.GotoAsync(GameUrl(forceWebGl: true));
        await page.Locator("#world-hud").WaitForAsync(new() { Timeout = 90000 });
        await CheckBuildAsync(page);
        await page.WaitForFunctionAsync("async () => {const s=await game.models.status();return s?.queue===0 && s.skinPreview==='ready';}", null, new() { Timeout = 120000 });
        await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.ready()"), "garden load missing");
        var mass = await RenderAsync<double>(page, "side => pivotReplay.stage(side)", side);
        await page.EvaluateAsync("() => game.probe('palmDebug',true)");
        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.PressAsync("r");
        var before = await Sample();
        Check(before.GetProperty("dragging").GetBoolean(), "heavy grip engaged");
        var pushed = await Advance("KeyW", 75);
        var held = await Advance(side == 0 ? "KeyW" : "", 15);
        var reversed = await Advance("KeyS", 40);
        var turn = Number(pushed,"yaw") - Number(before,"yaw");
        Check(Number(pushed,"contacts") > 0 && (side == 0 ? Math.Abs(turn) < 1e-6 : side * turn > .015),
            "turn follows the side of impact", new { side, turn, pushed });
        if (side == 0)
            foreach (var position in new[] { "x", "z", "px", "pz" })
                Check(Math.Abs(Number(held,position)-Number(pushed,position)) < 1e-6, "load and player pinned");
        Check(Number(reversed,"palmSamples") >= 100 && Number(reversed,"palmMax") < 1, "palm residual below 1 cm", reversed);
        Check(Number(reversed,"z") < Number(held,"z")-.025, "same grip reverses");
        await page.Keyboard.PressAsync("r");
        var released = await Sample();
        Check(released.GetProperty("collisions").GetBoolean() && !released.GetProperty("dragging").GetBoolean(), "released collider restored");
        Check(errors.IsEmpty, "browser errors", errors);
        var movementP95Ms = P95(reversed,"movement");
        var renderedP95Ms = P95(reversed,"draws");
        Log(new { Mode, side, mass, turnDegrees = turn*180/Math.PI, palmMaxCm = Number(reversed,"palmMax"),
            movementP95Ms, renderedP95Ms, within60FpsBudget = renderedP95Ms <= 1000d/60 });

        Task<JsonElement> Sample() => RenderAsync<JsonElement>(page, "() => pivotReplay.sample()");
        async Task<JsonElement> Advance(string key, int frames)
        {
            await RenderAsync<object?>(page, "a => pivotReplay.run(a.key,a.frames)", new { key, frames });
            await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.frames===0"), "fixed replay timed out", timeoutMs: 150000, intervalMs: 50);
            return await Sample();
        }
    }

    private static double Number(JsonElement sample, string key) => sample.GetProperty(key).GetDouble();

    private static double P95(JsonElement sample, string key)
    {
        var values = sample.GetProperty(key).EnumerateArray().Select(x => x.GetDouble()).Order().ToArray();
        Check(values.Length > 0, "timings present", key);
        return values[(int)Math.Ceiling(values.Length*.95)-1];
    }
}
