using Microsoft.Playwright;
using static BrowserTest;

internal static partial class CameraViews
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1200, Height = 800 } });
        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        await page.AddInitScriptAsync("""
            (() => {
                const pad = { id: 'Camera test pad', index: 0, connected: true, mapping: 'standard',
                    timestamp: 0, axes: [0, 0, 0, 0],
                    buttons: Array.from({ length: 17 }, () => ({ pressed: false, touched: false, value: 0 })) };
                globalThis.testPerspectivePad = pad;
                Object.defineProperty(navigator, 'getGamepads', { value: () => [pad] });
            })();
            """);
        await page.GotoAsync(GameUrl(forceWebGl: !GraphicsRenderer), new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var build = await CheckBuildAsync(page);
        await WaitAsync(() => page.EvaluateAsync<bool>("async () => !!(await window.game?.playerState?.())"), "Garden is ready.");
        Check(await page.EvaluateAsync<string>("() => game.mode") == Mode, "Expected garden renderer.");

        var core = await page.EvaluateAsync<string>("() => game.coreId()");
        Check((core == "graphics") == GraphicsRenderer, "The garden uses the requested renderer.", core);

        var canvas = page.Locator("#game-canvas");
        await canvas.FocusAsync();
        await LogGraphicsStatsAsync(page, "garden ready");
        await VerifyLookKeysAsync(office: false);
        await LogGraphicsStatsAsync(page, "after the look keys");
        await MiddleAsync(canvas);
        await VerifyAsync(office: false, view: 1);
        await VerifyLookKeysAsync(office: false);
        await SetR3Async(true);
        await VerifyAsync(office: false, view: 2);
        await Task.Delay(450);
        await VerifyAsync(office: false, view: 2);
        Check(await page.EvaluateAsync<bool>("() => document.pointerLockElement === null"),
            "Switching to close view with the gamepad does not capture the mouse.");
        await SetR3Async(false);
        await VerifyLookKeysAsync(office: false);
        await VerifyCloseMouseLookAsync(office: false);
        await page.Keyboard.PressAsync("v");
        await VerifyAsync(office: false, view: 0);
        await Button("Abrir painel do jogo").ClickAsync();
        await Button("Alternar câmera").ClickAsync();
        await VerifyAsync(office: false, view: 1);
        await VerifyPointerLockAsync(office: false);

        await Button("Ambientes").ClickAsync();
        await Button("Escritório").ClickAsync();
        canvas = page.Locator(".environment__scene #game-canvas");
        await VerifyAsync(office: true, view: 0);
        Check(await page.EvaluateAsync<string>("() => game.mode") == Mode, "Expected office renderer.");
        var officeCore = await page.EvaluateAsync<string>("() => game.coreId()");
        Check((officeCore == "graphics") == GraphicsRenderer, "The office uses the requested renderer.", officeCore);
        await canvas.FocusAsync();
        await VerifyLookKeysAsync(office: true);
        await MiddleAsync(canvas);
        await VerifyAsync(office: true, view: 1);
        await VerifyLookKeysAsync(office: true);
        await SetR3Async(true);
        await VerifyAsync(office: true, view: 2);
        await Task.Delay(450);
        await VerifyAsync(office: true, view: 2);
        Check(await page.EvaluateAsync<bool>("() => document.pointerLockElement === null"),
            "Switching to close view with the gamepad does not capture the mouse.");
        await SetR3Async(false);
        await VerifyLookKeysAsync(office: true);
        await VerifyCloseMouseLookAsync(office: true);
        await page.Keyboard.PressAsync("v");
        await VerifyAsync(office: true, view: 0);
        await Button("Abrir painel do jogo").ClickAsync();
        await Button("Alternar câmera").ClickAsync();
        await VerifyAsync(office: true, view: 1);
        await VerifyPointerLockAsync(office: true);

        Check(errors.IsEmpty, "Perspective switches produce no page errors.", errors);
        Log(new { build, core, mode = Mode, garden = true, office = true, inputs = new[] { "middle", "R3", "V", "button", "arrow-look", "mouse-look", "scroll", "escape" } });

        ILocator Button(string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
        Task MiddleAsync(ILocator target) => target.ClickAsync(new() { Button = MouseButton.Middle });
        Task SetR3Async(bool pressed) => page.EvaluateAsync("pressed => testPerspectivePad.buttons[11].pressed = pressed", pressed);

        async Task<CameraFrame> ReadLookAsync() => await ReadFrameAsync(page)
            ?? throw new InvalidOperationException("The renderer has no camera frame.");

        async Task VerifyPointerLockAsync(bool office)
        {
            await canvas.FocusAsync();
            await page.Keyboard.PressAsync("v");
            await VerifyAsync(office, view: 2);
            await WaitAsync(() => page.EvaluateAsync<bool>("() => document.pointerLockElement !== null && document.pointerLockElement === document.activeElement"),
                "Keyboard selection captures the mouse without clicking the game surface.", 4_000, 25);
            await VerifyCloseZoomAsync(office);
            await VerifyCloseMouseLookAsync(office, captured: true);
            await VerifyAimStanceAsync(office);
            await page.Keyboard.PressAsync("v");
            await VerifyAsync(office, view: 0);
        }

        async Task VerifyAimStanceAsync(bool office)
        {
            async Task<Stance> ReadStanceAsync()
            {
                var frame = await ReadFrameAsync(page, ankles: true);
                return frame is { Left: double left, Right: double right }
                    ? new Stance(frame.X, frame.Z, left, right)
                    : throw new InvalidOperationException("The renderer has no articulated player stance.");
            }

            var start = await ReadStanceAsync();
            var current = start;
            await page.Keyboard.DownAsync("d");
            try
            {
                await WaitAsync(async () =>
                {
                    current = await ReadStanceAsync();
                    Check(Math.Max(Math.Abs(current.Left), Math.Abs(current.Right)) < .54,
                        "The rendered ankles stay within reach during aimed lateral travel.", new { office, current });
                    return double.Hypot(current.X - start.X, current.Z - start.Z) > .8;
                }, $"The character strafes while aiming (office={office}).", 5_000, 35);
            }
            finally { await page.Keyboard.UpAsync("d"); }

            await WaitAsync(async () =>
            {
                current = await ReadStanceAsync();
                return current.Left < -.045 && current.Right > .045 && Math.Abs(current.Left + current.Right) < .04;
            }, $"The rendered feet return under the hips after stopping (office={office}).", 4_000, 25);
        }

        async Task VerifyCloseZoomAsync(bool office)
        {
            // Zoom and walking settle in simulated time. Under software rendering on a loaded
            // host one simulated second can take several real ones, so allow a longer wall time.
            const int ZoomWaitMs = 15_000;
            async Task<double> DistanceAsync()
            {
                var frame = await ReadLookAsync();
                return double.Hypot(frame.EyeX - frame.X, frame.EyeZ - frame.Z) /
                    Math.Sqrt(1 - frame.Vertical * frame.Vertical);
            }

            var initial = await DistanceAsync();
            Check(Math.Abs(initial - 2.15) < .02, "The close view starts at its default distance.", new { office, initial });
            await page.Mouse.WheelAsync(0, -1200);
            await WaitAsync(async () => Math.Abs(await DistanceAsync() - 1.85) < .01,
                $"Scroll in reaches the close camera's nearer limit (office={office}).", ZoomWaitMs, 25);
            await page.Mouse.WheelAsync(0, 4800);
            if (office)
            {
                await WaitAsync(async () => await DistanceAsync() > 2.55,
                    "Close zoom extends from the reception up to the back wall.", ZoomWaitMs, 25);
                Check(await DistanceAsync() < 3.75, "The office wall retracts the close camera.");

                await page.Keyboard.DownAsync("w");
                try
                {
                    await WaitAsync(async () => (await ReadLookAsync()).Z < 3.4,
                        "The player walks away from the wall into the aisle.", ZoomWaitMs, 25);
                }
                finally { await page.Keyboard.UpAsync("w"); }
            }
            try
            {
                await WaitAsync(async () => Math.Abs(await DistanceAsync() - 3.80) < .01,
                    $"Scroll out reaches the expanded limit in clear space (office={office}).", ZoomWaitMs, 25);
            }
            catch (InvalidOperationException)
            {
                Check(false, "Scroll out reaches the expanded limit in clear space.",
                    new { office, distance = await DistanceAsync(), look = await ReadLookAsync() });
            }
            if (office)
                await WaitForRestAsync();
        }

        // The released walk ends in simulated time: compare drawn frames, not wall time.
        async Task WaitForRestAsync()
        {
            await Task.Delay(250);
            if (!GraphicsRenderer) return;

            var still = await ReadLookAsync();
            var since = await FramesAsync();
            var last = since;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var trace = new List<string> { FormattableString.Invariant($"0s frame {since} ({still.X:F3}, {still.Z:F3})") };
            try
            {
                await WaitAsync(async () =>
                {
                    var look = await ReadLookAsync();
                    var frames = await FramesAsync();
                    if (frames != last)
                        trace.Add(FormattableString.Invariant(
                            $"{clock.Elapsed.TotalSeconds:F1}s frame {frames} ({look.X:F3}, {look.Z:F3})"));
                    last = frames;
                    if (double.Hypot(look.X - still.X, look.Z - still.Z) > .001)
                        (still, since) = (look, frames);
                    return frames - since >= 3;
                }, "The player comes to rest after the walk key is released.", 15_000, 25);
            }
            catch (InvalidOperationException)
            {
                Check(false, "The player comes to rest after the walk key is released.",
                    new { seconds = clock.Elapsed.TotalSeconds, last, since, samples = trace.Count, trace = trace.TakeLast(40) });
            }
        }

        Task<int> FramesAsync() =>
            page.EvaluateAsync<int>("async () => (await globalThis.ultimaGraphicsStats?.())?.frameTotal ?? 0");

        async Task VerifyCloseMouseLookAsync(bool office, bool captured = false)
        {
            var before = await ReadLookAsync();
            var bounds = await canvas.BoundingBoxAsync() ?? throw new InvalidOperationException("Missing game surface.");
            var x = bounds.X + bounds.Width / 2;
            var y = bounds.Y + bounds.Height / 2;
            if (captured)
            {
                // Chromium's headless mouse driver injects absolute positions even under pointer lock.
                await canvas.EvaluateAsync("""
                    canvas => {
                        canvas.dispatchEvent(new MouseEvent('mousemove', { movementX: 100, movementY: 35 }));
                    }
                    """);
            }
            else
            {
                await page.Mouse.MoveAsync(x, y);
                await page.Mouse.MoveAsync(x + 100, y + 35, new() { Steps = 5 });
            }
            var after = before;
            try
            {
                await WaitAsync(async () =>
                {
                    after = await ReadLookAsync();
                    return AngleDelta(after.Yaw, before.Yaw) > .1 && Math.Abs(after.Vertical - before.Vertical) > .04 &&
                        AngleDelta(after.Heading, after.Yaw) < .05 && double.Hypot(after.X - before.X, after.Z - before.Z) < .01;
                }, "Mouse motion alone turns and tilts the close camera and aims the stationary character.", 4_000, 25);
            }
            catch (InvalidOperationException exception)
            {
                throw new InvalidOperationException($"{exception.Message} {new { office, captured, before, after }}", exception);
            }

            await page.Keyboard.PressAsync("Escape");
            await WaitAsync(() => page.EvaluateAsync<bool>("() => document.pointerLockElement === null"),
                "Escape releases mouse capture.", 4_000, 25);
            var released = await ReadLookAsync();
            await page.Mouse.MoveAsync(x - 90, y - 35, new() { Steps = 5 });
            await Task.Delay(200);
            Check(AngleDelta((await ReadLookAsync()).Yaw, released.Yaw) < .02,
                "Escape stops mouse look until the player resumes.");
        }

        async Task VerifyLookKeysAsync(bool office)
        {
            var before = await ReadLookAsync();
            await page.Keyboard.DownAsync("ArrowRight");
            try
            {
                await WaitAsync(async () => Math.Abs(Math.IEEERemainder((await ReadLookAsync()).Yaw - before.Yaw, Math.Tau)) > .08,
                    "The right arrow turns the camera.", 4_000, 25);
            }
            catch (InvalidOperationException)
            {
                await LogGraphicsStatsAsync(page, "right arrow failed");
                await Task.Delay(30_000);
                await LogGraphicsStatsAsync(page, "30 s later");
                throw;
            }
            finally { await page.Keyboard.UpAsync("ArrowRight"); }

            var horizontal = await ReadLookAsync();
            await page.Keyboard.DownAsync("ArrowUp");
            try
            {
                await WaitAsync(async () => Math.Abs((await ReadLookAsync()).Vertical - horizontal.Vertical) > .045,
                    "The up arrow tilts the camera.", 4_000, 25);
            }
            finally { await page.Keyboard.UpAsync("ArrowUp"); }

            var after = await ReadLookAsync();
            Check(double.Hypot(after.X - before.X, after.Z - before.Z) < .01,
                "Arrow keys do not translate the player.", new { before, after, office });
        }

        async Task VerifyAsync(bool office, int view)
        {
            CameraFrame? latest = null;
            try
            {
                await WaitAsync(async () =>
                {
                    if (await page.EvaluateAsync<int>("async () => (await game.cameraState())?.view ?? -1") != view)
                        return false;
                    latest = await ReadFrameAsync(page);
                    if (latest is null || latest.Visible == (view == 1)) return false;
                    var dx = latest.EyeX - latest.X;
                    var dz = latest.EyeZ - latest.Z;
                    var distance = double.Hypot(dx, dz);
                    return view switch
                    {
                        1 => distance < .02 && latest.EyeY - latest.Y > 1.5,
                        2 => distance < 3.81 && dx * Math.Sin(latest.Heading) + dz * Math.Cos(latest.Heading) < -.1,
                        _ => distance > .2
                    };
                }, $"Perspective {view} displayed and correctly placed in {(office ? "office" : "garden")}.", 20_000);
            }
            catch (InvalidOperationException error)
            {
                throw new InvalidOperationException($"{error.Message} Last frame: {latest}", error);
            }
        }
    }

    private static double AngleDelta(double a, double b) => Math.Abs(Math.IEEERemainder(a - b, Math.Tau));
}
