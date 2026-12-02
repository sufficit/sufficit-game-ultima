using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static class ContactPivot
{
    internal static async Task RunAsync(IBrowser browser, bool profile = false)
    {
        var fixture = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "contact-pivot-probe.js"));
        var cases = profile
            ? Enumerable.Range(0, 6).Select(i => (side: 1, debug: i % 4 is 0 or 3, trial: i / 2 + 1))
            : new[] { -1, 0, 1 }.Select(side => (side, debug: true, trial: 0));
        foreach (var (side, debug, trial) in cases)
        {
            var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1120, Height = 780 } });
            try { await ReplayAsync(page, fixture, side, debug, trial); }
            finally { await page.CloseAsync(); }
        }
    }

    private static async Task ReplayAsync(IPage page, string fixture, int side, bool debug, int trial)
    {
        var errors = TrackErrors(page);
        if (trial > 0)
            await page.GotoAsync("data:text/html,<title>Frame pacing calibration</title>");
        var idleTiming = trial > 0 ? await MeasureIdleAsync(page) : (JsonElement?)null;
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
                .Replace("const frameStart = performance.now();", "const frameStart = performance.now(); pivotReplay.begin(frameStart);")
                .Replace("const active = frameStart < activeDrawUntil;", "pivotReplay.prepared(); const active = frameStart < activeDrawUntil;")
                .Replace("            scene.render();", "            pivotReplay.beforeDraw(); scene.render(); pivotReplay.afterDraw();")
                .Replace("        tick(performance.now());", "        tick(performance.now()); pivotReplay.end();");
            await route.FulfillAsync(new() { Response = response, Body = body });
        });
        await page.GotoAsync(GameUrl(forceWebGl: true));
        await page.Locator("#world-hud").WaitForAsync(new() { Timeout = 90000 });
        await CheckBuildAsync(page);
        await page.WaitForFunctionAsync("async () => {const s=await game.models.status();return s?.queue===0 && s.skinPreview==='ready';}", null, new() { Timeout = 120000 });
        await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.ready()"), "garden load missing");
        var verifyGrass = Environment.GetEnvironmentVariable("ULTIMA_VERIFY_GRASS") == "1";
        if (verifyGrass)
            await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.lawnReady()"), "authored garden lawn missing", timeoutMs: 90000);
        var mass = await RenderAsync<double>(page, "side => pivotReplay.stage(side)", side);
        var actualDebug = await page.EvaluateAsync<bool>("flag => game.probe('palmDebug',flag)", debug);
        Check(actualDebug == debug, "contact overlay matches the requested mode");
        var captureGpu = trial > 0 && Environment.GetEnvironmentVariable("ULTIMA_GPU_TIMING") != "0";
        if (trial > 0)
        {
            await RenderAsync<object?>(page, "capture => pivotReplay.enableProfile(capture)", captureGpu);
            await page.WaitForTimeoutAsync(2000);
        }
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
        if (debug) Check(Number(reversed,"palmSamples") >= 100 && Number(reversed,"palmMax") < 1, "palm residual below 1 cm", reversed);
        Check(Number(reversed,"z") < Number(held,"z")-.025, "same grip reverses");
        await page.Keyboard.PressAsync("r");
        var released = await Sample();
        Check(released.GetProperty("collisions").GetBoolean() && !released.GetProperty("dragging").GetBoolean(), "released collider restored");
        Check(errors.IsEmpty, "browser errors", errors);
        if (trial > 0)
            await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.drainGpu()"), "GPU queries pending");
        if (verifyGrass)
            Check(await RenderAsync<bool>(page, "() => pivotReplay.verifyGrassGeometry()"), "rendered grass geometry parity");
        var timing = await Sample();
        var frames = timing.GetProperty("cpu").GetArrayLength();
        var submissions = timing.GetProperty("submit").GetArrayLength();
        Check(frames == 130 && submissions > 0 && submissions <= frames, "complete frame capture");
        foreach (var stage in new[] { "simulation", "movement", "prepare" })
            Check(timing.GetProperty(stage).GetArrayLength() == frames, "missing frame stage", stage);
        var stages = timing.GetProperty("stages");
        var stageP95Ms = new Dictionary<string, double>();
        if (trial > 0)
            foreach (var stage in stages.EnumerateObject())
            {
                Check(stage.Value.GetArrayLength() == submissions, "missing render stage", stage.Name);
                stageP95Ms.Add(stage.Name, P95(stages, stage.Name));
            }
        var interval = P95(timing, "draws");
        JsonElement? afterReplayIdle = null;
        if (trial > 0)
        {
            await RenderAsync<object?>(page, "() => pivotReplay.stopDrawing()");
            afterReplayIdle = await MeasureIdleAsync(page);
        }
        Log(new { Mode, side, debug, trial, mass, captureGpu, idleTiming, afterReplayIdle, stageP95Ms, turnDegrees = turn*180/Math.PI, frames,
            rafIntervalP95 = timing.GetProperty("rafIntervals").GetArrayLength() > 0 ? P95(timing,"rafIntervals") : (double?)null,
            rafDelayP95 = timing.GetProperty("rafDelay").GetArrayLength() > 0 ? P95(timing,"rafDelay") : (double?)null,
            skipped = frames - submissions, render = timing.GetProperty("render"),
            palmMaxCm = Number(reversed,"palmMax"), movementP95Ms = P95(timing,"movement"), simulation = P95(timing,"simulation"), prepare = P95(timing,"prepare"),
            submit = P95(timing,"submit"), cpu = P95(timing,"cpu"), gpuSamples = timing.GetProperty("gpu").GetArrayLength(),
            gpu = timing.GetProperty("gpu").GetArrayLength() > 0 ? P95(timing,"gpu") : (double?)null,
            averageFps = 1000d / timing.GetProperty("draws").EnumerateArray().Average(x => x.GetDouble()),
            renderedP95Ms = interval, within60FpsBudget = interval <= 1000d/60, within90 = interval <= 1000d/90 });

        Task<JsonElement> Sample() => RenderAsync<JsonElement>(page, "() => pivotReplay.sample()");
        async Task<JsonElement> Advance(string key, int frames)
        {
            await RenderAsync<object?>(page, "a => pivotReplay.run(a.key,a.frames)", new { key, frames });
            await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.frames===0"), "fixed replay timed out", timeoutMs: 150000, intervalMs: 50);
            return await Sample();
        }
    }

    // Raw browser cadence in the same window, before navigation and after the final draw.
    private static Task<JsonElement> MeasureIdleAsync(IPage page) =>
        page.EvaluateAsync<JsonElement>("""
            async () => {
                const intervals = [];
                let last;
                for (let i = 0; i < 91; i++) {
                    await new Promise(requestAnimationFrame);
                    const now = performance.now();
                    if (last !== undefined) intervals.push(now - last);
                    last = now;
                }
                intervals.sort((a,b) => a-b);
                return { median: intervals[44], p95: intervals[85], screenX, screenY };
            }
            """);

    private static double Number(JsonElement sample, string key) => sample.GetProperty(key).GetDouble();

    private static double P95(JsonElement sample, string key)
    {
        var values = sample.GetProperty(key).EnumerateArray().Select(x => x.GetDouble()).Order().ToArray();
        Check(values.Length > 0, "timings present", key);
        return values[(int)Math.Ceiling(values.Length*.95)-1];
    }
}
