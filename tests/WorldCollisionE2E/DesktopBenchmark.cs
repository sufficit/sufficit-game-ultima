using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>Measures a stationary Standard scene using the Graphics worker on a real desktop.</summary>
internal static partial class DesktopBenchmark
{
    private const int Width = 1280, Height = 720, Trials = 3;
    private const int WarmupMs = 7000, SampleMs = 6500;

    internal static async Task RunAsync(IBrowser browser, string[] browserArgs)
    {
        Check(Environment.GetEnvironmentVariable("ULTIMA_HEADED") == "1", "desktop benchmark requires ULTIMA_HEADED=1");
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var scene = new Uri(site, "?renderer=graphics&live=0&rede=0&gfx=padrao&at=1796040000000");
        var display = Environment.GetEnvironmentVariable("ULTIMA_BENCH_DISPLAY");
        var origin = (Environment.GetEnvironmentVariable("ULTIMA_BENCH_ORIGIN") ?? "60,70")
            .Split(',').Select(value => int.Parse(value, CultureInfo.InvariantCulture)).ToArray();
        Check(origin.Length == 2, "ULTIMA_BENCH_ORIGIN must contain x,y");
        Check(!string.IsNullOrWhiteSpace(display), "set ULTIMA_BENCH_DISPLAY to the monitor and refresh rate on this desktop");
        var browserSession = await browser.NewBrowserCDPSessionAsync();
        var gpu = (await browserSession.SendAsync("SystemInfo.getInfo"))!.Value.GetProperty("gpu");
        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(10) };
        var build = await http.GetStringAsync(new Uri(site, "build.json"));
        using var manifest = JsonDocument.Parse(build);
        Log(new { scenario = "desktop-benchmark", build = manifest.RootElement.GetProperty("build").GetString(),
            scene, browser.Version, browserArgs, display, origin, gpu = gpu.GetProperty("devices"), viewport = new[] { Width, Height },
            dpr = 1, warmupMs = WarmupMs, sampleMs = SampleMs, trials = Trials });

        for (var trial = 1; trial <= Trials; trial++)
        {
            await using var context = await browser.NewContextAsync(new()
            {
                ViewportSize = new() { Width = Width, Height = Height }, DeviceScaleFactor = 1, ServiceWorkers = ServiceWorkerPolicy.Block
            });
            var page = await context.NewPageAsync();
            var pageSession = await context.NewCDPSessionAsync(page);
            await pageSession.SendAsync("Network.enable");
            await pageSession.SendAsync("Network.setCacheDisabled", new() { ["cacheDisabled"] = true });
            await page.BringToFrontAsync();
            var window = (await pageSession.SendAsync("Browser.getWindowForTarget"))!.Value;
            await pageSession.SendAsync("Browser.setWindowBounds", new()
            {
                ["windowId"] = window.GetProperty("windowId").GetInt32(),
                ["bounds"] = new { left = origin[0], top = origin[1], width = 1320, height = 850 }
            });
            await page.WaitForFunctionAsync("p => Math.abs(screenX - p[0]) <= 8 && Math.abs(screenY - p[1]) <= 8",
                origin, new() { Timeout = 5000 });
            await page.SetViewportSizeAsync(Width, Height);
            var bounds = await ReadWindowAsync(pageSession);
            await page.AddInitScriptAsync("""
                (() => {
                    if (window !== window.top) return;
                    const ticks = [];
                    const clock = globalThis.ultimaBenchmark = { ticks, hidden: document.hidden };
                    addEventListener('visibilitychange', () => clock.hidden ||= document.hidden);
                    clock.startMs = performance.mark('ultima.bench.startup.begin').startTime;
                    const tick = time => {
                        if (clock.done) return;
                        ticks.push(time);
                        requestAnimationFrame(tick);
                    };
                    requestAnimationFrame(tick);
                    new MutationObserver((_, observer) => {
                        const status = document.documentElement?.dataset.graphicsGame;
                        if (status === 'ready' || status?.startsWith('error')) {
                            clock.readyMs = performance.mark('ultima.bench.startup.ready').startTime;
                            observer.disconnect();
                        }
                    }).observe(document, { attributes: true, attributeFilter: ['data-graphics-game'], subtree: true });
                })();
                """);
            var trace = await StartTraceAsync(browserSession);
            var start = Stopwatch.StartNew();
            await page.GotoAsync(scene.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded, Timeout = 90_000 });
            await page.WaitForFunctionAsync("() => ultimaBenchmark.readyMs !== undefined", null, new() { Timeout = 120_000 });
            Check(await page.EvaluateAsync<string>("() => document.documentElement.dataset.graphicsGame") == "ready",
                "Graphics worker started", scene);
            var startupObservedMs = start.Elapsed.TotalMilliseconds;
            await page.WaitForTimeoutAsync(WarmupMs);
            var before = await ReadWindowAsync(pageSession);
            var samples = await page.EvaluateAsync<JsonElement>("""
                async sampleMs => {
                    const clock = ultimaBenchmark;
                    const steadyStart = performance.mark('ultima.bench.steady.begin').startTime;
                    await new Promise(resolve => setTimeout(resolve, sampleMs));
                    const steadyEnd = performance.mark('ultima.bench.steady.end').startTime;
                    clock.done = true;
                    const stats = await ultimaGraphicsStats();
                    return {
                        startup: clock.ticks.filter(time => time >= clock.startMs && time <= clock.readyMs).map(time => time - clock.startMs),
                        steady: clock.ticks.filter(time => time >= steadyStart && time <= steadyEnd).map(time => time - steadyStart),
                        readyMs: clock.readyMs, startupMs: clock.readyMs - clock.startMs, steadyMs: steadyEnd - steadyStart, adapter: stats?.adapter,
                        visible: document.visibilityState, hidden: clock.hidden, focused: document.hasFocus(),
                        viewport: [innerWidth, innerHeight], dpr: devicePixelRatio
                    };
                }
                """, SampleMs).WaitAsync(TimeSpan.FromSeconds(25));
            var result = await ReadTraceAsync(browserSession, trace);
            var after = await ReadWindowAsync(pageSession);
            Check(bounds.ToString() == before.ToString() && before.ToString() == after.ToString(),
                "window bounds remain fixed", new { bounds, before, after });
            Check(!samples.GetProperty("hidden").GetBoolean() && samples.GetProperty("focused").GetBoolean(),
                "browser remained visible and finished focused", samples.GetProperty("visible"));
            Check(samples.GetProperty("viewport").EnumerateArray().Select(v => v.GetInt32()).SequenceEqual([Width, Height])
                && Math.Abs(samples.GetProperty("dpr").GetDouble() - 1) < .001, "viewport and DPR match the benchmark",
                new { viewport = samples.GetProperty("viewport"), dpr = samples.GetProperty("dpr"), after });
            Log(new { trial, window = bounds, startupObservedMs, readyMs = samples.GetProperty("readyMs"),
                adapter = samples.GetProperty("adapter"),
                startup = new { callbacks = CallbackSeries(samples, "startup", "startupMs"), presentation = result.Startup },
                steady = new { callbacks = CallbackSeries(samples, "steady", "steadyMs"), presentation = result.Steady },
                canvasFramesMatched = result.Matched, canvasDispatches = result.Dispatches });
        }
    }

    private static async Task<JsonElement> ReadWindowAsync(ICDPSession session) =>
        (await session.SendAsync("Browser.getWindowForTarget"))!.Value.GetProperty("bounds");

    private static object CallbackSeries(JsonElement sample, string phase, string duration) =>
        Series(sample.GetProperty(phase).EnumerateArray().Select(x => x.GetDouble()).ToArray(),
            sample.GetProperty(duration).GetDouble());

    private static object Series(double[] times, double duration)
    {
        var intervals = times.Skip(1).Zip(times, (next, previous) => next - previous).Order().ToArray();
        return new { count = times.Length, durationMs = Math.Round(duration, 2),
            hz = Math.Round(times.Length * 1000 / duration, 2),
            firstMs = times.Length == 0 ? (double?)null : Math.Round(times[0], 2),
            p95IntervalMs = intervals.Length == 0 ? (double?)null : Math.Round(intervals[(int)Math.Ceiling(intervals.Length * .95) - 1], 2) };
    }
}
