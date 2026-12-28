using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The measuring panel (?gpuTiming=1) of the game page, drawn by the worker, leaves its waiting text and shows the time of
/// the GPU passes. Emulated WebGPU is enough: it checks that figures arrive, not their values.
/// </summary>
internal static class TimingPanel
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 } });
        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        await page.GotoAsync(GameUrl() + "&gpuTiming=1", new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var text = "";
        async Task<bool> ShowsAsync(Func<string, bool> condition)
        {
            text = await page.EvaluateAsync<string?>("() => document.querySelector('#graphics-timing pre')?.textContent ?? null") ?? "";
            return condition(text);
        }
        try
        {
            await WaitAsync(() => ShowsAsync(t => t.Contains("Placa:")), "The panel shows the first statistics.");
            await WaitAsync(() => ShowsAsync(t => t.Split('\n').Any(line =>
                line.StartsWith("Etapas da placa", StringComparison.Ordinal) && !line.EndsWith("n/d", StringComparison.Ordinal))),
                "The panel shows the time of the GPU passes.");
        }
        catch (InvalidOperationException error)
        {
            Check(false, error.Message, new { text, errors });
        }
        Log(new { scenario = "timing-panel", text });
        await page.CloseAsync();
    }
}
