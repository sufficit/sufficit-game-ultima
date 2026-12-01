using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The game page itself over the Sufficit.Graphics scene (/?renderer=graphics, docs/PLAN-GRAPHICS-RENDERER.md
/// checkpoint 9): the scene starts in the page's canvas, the interface receives its ticks, and walking to the
/// Guardian raises the page's talk hint. Needs Chromium WebGPU flags (see GraphicsTiming).
/// </summary>
internal static class GraphicsHostPage
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1100, Height = 700 } });
        var errors = new System.Collections.Concurrent.ConcurrentQueue<string>();
        page.PageError += (_, error) => errors.Enqueue(error);
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        var api = Environment.GetEnvironmentVariable("ULTIMA_API") ?? "http://127.0.0.1:19999";
        await page.GotoAsync(new Uri(site, "?renderer=graphics&live=0&rede=0&api=" + Uri.EscapeDataString(api)).AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => document.documentElement.dataset.graphicsGame === 'ready'"),
            "the Graphics scene starts in the game page", 120_000);
        static Task<JsonElement> Stats(IPage p) => p.EvaluateAsync<JsonElement>("() => globalThis.ultimaGraphicsStats()");
        await WaitAsync(async () => (await Stats(page)).GetProperty("characters").GetInt32() >= 3,
            "the page's model loader fills the scene with the characters", 90_000);
        var start = (await Stats(page)).GetProperty("player");
        // The Guardian stands 14 m behind the spawn; the page shows its talk hint when the player arrives.
        await page.Locator("#game-canvas").ClickAsync();
        await page.Keyboard.DownAsync("KeyS");
        try
        {
            await WaitAsync(async () => await page.GetByText("Perto da Guardiã").CountAsync() > 0,
                "the page shows the talk hint near the Guardian", 60_000);
        }
        finally
        {
            await page.Keyboard.UpAsync("KeyS");
        }
        // The page's world clock anchors the scene's sky, and E opens the conversation: the page freezes the player
        // and names the Guardian as the partner the characters turn to.
        await WaitAsync(async () => (await Stats(page)).GetProperty("clock").GetBoolean(), "the page's world clock reaches the scene", 30_000);
        await page.Keyboard.PressAsync("KeyE");
        await WaitAsync(async () =>
        {
            var stats = await Stats(page);
            return stats.GetProperty("frozen").GetBoolean() && stats.GetProperty("partner").GetString() == "npc";
        }, "E opens the conversation and the scene freezes facing the Guardian", 30_000);
        var near = (await Stats(page)).GetProperty("player");
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE") is { Length: > 0 } capture) await page.ScreenshotAsync(new() { Path = capture });
        Check(errors.IsEmpty, "no page errors on the game page", errors);
        Log(new { scenario = "graphics-host", start = start.ToString(), near = near.ToString() });
    }
}
