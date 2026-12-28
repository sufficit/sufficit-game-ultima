using System.Diagnostics;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// Test branch only: whether the page keeps answering while the player stands still, against the same page walking
/// (?walk=1). Every probe reads the page text, as a browser tool does, and the scene statistics, each with a limit.
/// </summary>
internal static class IdleHang
{
    private const int Probes = 18, ProbeLimitMs = 20_000, PauseMs = 5_000;

    internal static async Task RunAsync(IBrowser browser)
    {
        var walking = await MeasureAsync(browser, "walking", "&walk=1");
        var idle = await MeasureAsync(browser, "idle", "");
        var idlePlain = await MeasureAsync(browser, "idle without panel", "", panel: false);
        Log(new { scenario = "idle-hang", walking, idle, idlePlain });
        Check(walking == 0 && idle == 0 && idlePlain == 0, "the page answers every probe", new { walking, idle, idlePlain });
    }

    // The number of probes the page left without an answer.
    private static async Task<int> MeasureAsync(IBrowser browser, string name, string query, bool panel = true)
    {
        var site = Environment.GetEnvironmentVariable("ULTIMA_SITE")!;
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 } });
        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        await page.GotoAsync(site + "?renderer=graphics&live=0&rede=0&api=http%3A%2F%2F127.0.0.1%3A19999"
            + (panel ? "&gpuTiming=1" : "") + query, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitAsync(() => page.EvaluateAsync<bool>("() => document.documentElement.dataset.graphicsGame === 'ready'"),
            name + ": the scene is ready");
        var silent = 0;
        for (var i = 0; i < Probes && silent < 3; i++)
        {
            var text = await ProbeAsync(page, "() => String(document.body.innerText.length)");
            var stats = await ProbeAsync(page, "async () => JSON.stringify(await globalThis.ultimaGraphicsStats?.() ?? null)");
            if (text.Answer is null || stats.Answer is null) silent++;
            Log(new { name, probe = i, textMs = text.Ms, textLength = text.Answer, statsMs = stats.Ms, stats = Brief(stats.Answer) });
            await Task.Delay(PauseMs);
        }
        Log(new { name, silent, errors = errors.Take(10) });
        // Closing a page that hangs can hang too.
        await Task.WhenAny(page.CloseAsync(), Task.Delay(ProbeLimitMs));
        return silent;
    }

    private static async Task<(string? Answer, long Ms)> ProbeAsync(IPage page, string script)
    {
        var clock = Stopwatch.StartNew();
        var answer = page.EvaluateAsync<string>(script);
        if (await Task.WhenAny(answer, Task.Delay(ProbeLimitMs)) != answer)
        {
            _ = answer.ContinueWith(late => late.Exception, TaskScheduler.Default);
            return (null, clock.ElapsedMilliseconds);
        }
        return (await answer, clock.ElapsedMilliseconds);
    }

    private static object? Brief(string? json)
    {
        if (json is null or "null") return null;
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        return new { fps = Read(root, "fps"), frames = Read(root, "frameCount"), rebuilds = Read(root, "rebuilds"), waited = Read(root, "asyncFrames") };
    }

    private static double? Read(JsonElement root, string key) =>
        root.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : null;
}
