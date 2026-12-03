using System.Collections.Concurrent;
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
        var options = new BrowserNewPageOptions { HasTouch = !MainThread && !profile, ViewportSize = new() { Width = 1120, Height = 780 } };
        // A compositor can assign successive windows different display clocks on a mixed-refresh desktop.
        // Reuse the surface in this control; ReplayAsync still reloads and stages the garden for every trial.
        var sameWindow = profile && Environment.GetEnvironmentVariable("ULTIMA_PIVOT_SAME_WINDOW") == "1";
        var shared = sameWindow ? await browser.NewPageAsync(options) : null;
        var sharedErrors = shared == null ? null : TrackErrors(shared);
        try
        {
            foreach (var (side, debug, trial) in cases)
            {
                var page = shared ?? await browser.NewPageAsync(options);
                try { await ReplayAsync(page, fixture, side, debug, trial, sameWindow, sharedErrors ?? TrackErrors(page)); }
                finally
                {
                    if (shared == null) await page.CloseAsync();
                    else await page.UnrouteAllAsync();
                }
            }
        }
        finally { if (shared != null) await shared.CloseAsync(); }
    }

    private static async Task ReplayAsync(IPage page, string fixture, int side, bool debug, int trial, bool sameWindow,
        ConcurrentQueue<string> errors)
    {
        if (int.TryParse(Environment.GetEnvironmentVariable("ULTIMA_REPLAY_WINDOW_X"), out var left))
            await PositionWindowAsync(page, left);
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
        var mass = await RenderAsync<double>(page, "side => pivotReplay.stage(side)", side);
        var verifyGrass = Environment.GetEnvironmentVariable("ULTIMA_VERIFY_GRASS") == "1";
        if (verifyGrass || trial > 0)
            await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.lawnReady()"), "authored garden lawn missing", timeoutMs: 90000);
        var nativeSize = Environment.GetEnvironmentVariable("ULTIMA_PIVOT_NATIVE_SIZE") == "1";
        if (nativeSize) await RenderAsync<object?>(page, "() => pivotReplay.pinNativeResolution()");
        var actualDebug = await page.EvaluateAsync<bool>("flag => game.probe('palmDebug',flag)", debug);
        Check(actualDebug == debug, "contact overlay matches the requested mode");
        var measureStages = trial > 0 && Environment.GetEnvironmentVariable("ULTIMA_STAGE_TIMING") != "0";
        var captureGpu = measureStages && Environment.GetEnvironmentVariable("ULTIMA_GPU_TIMING") != "0";
        if (trial > 0)
        {
            await RenderAsync<object?>(page, "flags => pivotReplay.enableProfile(flags)", new { measureStages, captureGpu });
            await page.WaitForTimeoutAsync(2000);
        }
        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.PressAsync("r");
        var before = await Sample();
        Check(before.GetProperty("dragging").GetBoolean(), "heavy grip engaged");
        var measureOwner = trial > 0 && Environment.GetEnvironmentVariable("ULTIMA_OWNER_TIMING") == "1";
        if (measureOwner)
            await page.EvaluateAsync("""
                label => {
                    performance.mark(label + "/begin");
                    const state = window.pivotOwner = { label, intervals: [], delays: [], previous: null, hidden: false };
                    const tick = t => {
                        state.delays.push(performance.now() - t);
                        state.hidden ||= document.hidden;
                        if (state.previous !== null) state.intervals.push(t - state.previous);
                        state.previous = t;
                        state.frame = requestAnimationFrame(tick);
                    };
                    state.frame = requestAnimationFrame(tick);
                }
                """, $"garden-pivot/{Mode}/{trial}/{(debug ? "overlay" : "plain")}");
        var pushed = await Advance("KeyW", 75);
        var held = await Advance(side == 0 ? "KeyW" : "", 15);
        var reversed = await Advance("KeyS", 40);
        JsonElement? owner = measureOwner ? await page.EvaluateAsync<JsonElement>("""
            () => {
                const state = window.pivotOwner;
                performance.mark(state.label + "/end");
                cancelAnimationFrame(state.frame);
                delete window.pivotOwner;
                const intervals = state.intervals.sort((a,b) => a-b);
                const count = intervals.length;
                const delays = state.delays.sort((a,b) => a-b);
                return { count, callbackDelayP95: delays.length ? delays[Math.ceil(delays.length * .95) - 1] : null, p95: count ? intervals[Math.ceil(count * .95) - 1] : null,
                    hidden: state.hidden, focused: document.hasFocus() };
            }
            """) : null;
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
        if (nativeSize)
        {
            var sizes = timing.GetProperty("render").GetProperty("sizes");
            Check(sizes.GetArrayLength() == 1 && sizes[0].GetString() == "1120x780",
                "native render dimensions held throughout the replay", sizes);
        }
        var frames = timing.GetProperty("cpu").GetArrayLength();
        var submissions = timing.GetProperty("submit").GetArrayLength();
        Check(frames == 130 && submissions > 0 && submissions <= frames, "complete frame capture");
        foreach (var stage in new[] { "simulation", "movement", "prepare" })
            Check(timing.GetProperty(stage).GetArrayLength() == frames, "missing frame stage", stage);
        var stages = timing.GetProperty("stages");
        var stageP95Ms = new Dictionary<string, double>();
        if (measureStages)
            foreach (var stage in stages.EnumerateObject())
            {
                Check(stage.Value.GetArrayLength() == submissions, "missing render stage", stage.Name);
                stageP95Ms.Add(stage.Name, P95(stages, stage.Name));
            }
        // Each input segment has its own first draw. Polling gaps between segments are outside the replay.
        Check(timing.GetProperty("submissionIntervals").GetArrayLength() == timing.GetProperty("draws").GetArrayLength(),
            "draw starts paired with callback starts");
        var interval = P95(timing, "submissionIntervals");
        JsonElement? afterReplayIdle = null;
        if (trial > 0)
        {
            await RenderAsync<object?>(page, "() => pivotReplay.stopDrawing()");
            afterReplayIdle = await MeasureIdleAsync(page);
        }
        Log(new { Mode, side, debug, trial, mass, measureStages, captureGpu, sameWindow, idleTiming, afterReplayIdle, owner, stageP95Ms, turnDegrees = turn*180/Math.PI, frames,
            rafIntervalP95 = timing.GetProperty("rafIntervals").GetArrayLength() > 0 ? P95(timing,"rafIntervals") : (double?)null,
            rafDelayP95 = timing.GetProperty("rafDelay").GetArrayLength() > 0 ? P95(timing,"rafDelay") : (double?)null,
            skipped = frames - submissions, render = timing.GetProperty("render"),
            palmMaxCm = Number(reversed,"palmMax"), movementP95Ms = P95(timing,"movement"), simulation = P95(timing,"simulation"), prepare = P95(timing,"prepare"),
            submit = P95(timing,"submit"), cpu = P95(timing,"cpu"), gpuSamples = timing.GetProperty("gpu").GetArrayLength(),
            gpu = timing.GetProperty("gpu").GetArrayLength() > 0 ? P95(timing,"gpu") : (double?)null,
            averageFps = 1000d / timing.GetProperty("submissionIntervals").EnumerateArray().Average(x => x.GetDouble()),
            callbackStartP95Ms = P95(timing, "draws"), renderedP95Ms = interval, within60FpsBudget = interval <= 1000d/60, within90 = interval <= 1000d/90 });

        if (trial == 0 && side != 0)
        {
            await RenderAsync<double>(page, "side => pivotReplay.stage(side)", side);
            var gripX = await RenderAsync<double>(page, "side => pivotReplay.offsetGrip(side)", side)
                .WaitAsync(TimeSpan.FromSeconds(15));
            if (side < 0) await page.Keyboard.PressAsync("r");
            else
            {
                await SelectGripAt(gripX);
                await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.sample().dragging"), "surface click must engage grip", timeoutMs: 2000);
            }
            var gripped = await Sample();
            Check(gripped.GetProperty("dragging").GetBoolean(), "grip near end of log", new { side, gripX });
            await Advance("", 3);
            gripped = await Sample();
            var slid = await Advance(side < 0 ? "KeyD" : "KeyA", 24);
            Check((Number(gripped,"px") - Number(slid,"px")) * side > .10 &&
                Math.Abs(Number(slid,"x") - Number(gripped,"x")) < 1e-6 &&
                Math.Abs(Number(slid,"z") - Number(gripped,"z")) < 1e-6 &&
                slid.GetProperty("dragging").GetBoolean(), "walk along stationary log while holding grip",
                new { side, before = Number(gripped,"px"), after = Number(slid,"px") });
            for (var hand = 0; hand < 2; hand++)
            {
                var palmTravel = (gripped.GetProperty("palmX")[hand].GetDouble() -
                    slid.GetProperty("palmX")[hand].GetDouble()) * side;
                Check(palmTravel > .05 && slid.GetProperty("palmError")[hand].GetDouble() < 1,
                    "each rendered palm follows the surface within one centimetre", new { hand, palmTravel, error = slid.GetProperty("palmError") });
            }
            if (side > 0)
            {
                await SelectGripAt(gripX);
                var retargeted = await Advance("", 36);
                Check(retargeted.GetProperty("dragging").GetBoolean() &&
                    Number(retargeted,"px") > Number(slid,"px") + .07 &&
                    Math.Abs(Number(retargeted,"x") - Number(slid,"x")) < 1e-6,
                    "tap another surface point on the held log and sidestep back");
            }
            var moved = await Advance("KeyW", 12);
            Check(Number(moved,"z") > Number(gripped,"z") + .01, "off-centre grip moves log");
            await page.Keyboard.PressAsync("r");
        }
        Check(errors.IsEmpty, "browser errors after off-centre grip", errors);

        async Task SelectGripAt(double gripX)
        {
            var pixel = await RenderAsync<double[]>(page, "x => pivotReplay.gripPixel(x)", gripX)
                .WaitAsync(TimeSpan.FromSeconds(15));
            var canvas = (await page.Locator("#game-canvas").BoundingBoxAsync())!;
            var cx = canvas.X + (float)pixel[0] * canvas.Width;
            var cy = canvas.Y + (float)pixel[1] * canvas.Height;
            var element = await page.EvaluateAsync<string>("p => document.elementFromPoint(p.x,p.y)?.id", new { x=(double)cx, y=(double)cy });
            Check(element == "game-canvas", "contact point visible on canvas", new { cx, cy, element });
            if (MainThread) await page.Mouse.ClickAsync(cx, cy);
            else await page.Touchscreen.TapAsync(cx, cy);
        }

        Task<JsonElement> Sample() => RenderAsync<JsonElement>(page, "() => pivotReplay.sample()");
        async Task<JsonElement> Advance(string key, int frames)
        {
            await RenderAsync<object?>(page, "a => pivotReplay.run(a.key,a.frames)", new { key, frames });
            await WaitAsync(() => RenderAsync<bool>(page, "() => pivotReplay.frames===0"), "fixed replay timed out", timeoutMs: 150000, intervalMs: 50);
            return await Sample();
        }
    }

    // Position only the test window, retaining the same viewport on a multi-monitor X11 desktop.
    private static async Task PositionWindowAsync(IPage page, int left)
    {
        var session = await page.Context.NewCDPSessionAsync(page);
        try
        {
            var window = await session.SendAsync("Browser.getWindowForTarget");
            await session.SendAsync("Browser.setWindowBounds", new Dictionary<string, object>
            {
                ["windowId"] = window!.Value.GetProperty("windowId").GetInt32(),
                ["bounds"] = new { left, top = 40 }
            });
            await page.WaitForFunctionAsync("left => Math.abs(screenX - left) < 24", left, new() { Timeout = 5000 });
        }
        finally { await session.DetachAsync(); }
    }

    // Raw browser cadence in the same window, before navigation and after the final draw.
    private static async Task<JsonElement?> MeasureIdleAsync(IPage page)
    {
        try
        {
            return await page.EvaluateAsync<JsonElement>("""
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
            """).WaitAsync(TimeSpan.FromSeconds(15));
        }
        catch (PlaywrightException ex) when (!page.IsClosed && ex.Message.Contains("Execution context was destroyed", StringComparison.Ordinal))
        {
            Console.Error.WriteLine("Idle animation frame calibration interrupted by navigation.");
            return null;
        }
        catch (TimeoutException)
        {
            Console.Error.WriteLine("Idle animation frame calibration timed out.");
            return null;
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
