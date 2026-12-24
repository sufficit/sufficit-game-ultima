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
        await page.GotoAsync(new Uri(site, "?renderer=graphics&outfit=long-sleeve&rede=0&api=" + Uri.EscapeDataString(api)).AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => document.documentElement.dataset.graphicsGame === 'ready'"),
            "the Graphics scene starts in the game page", 120_000);
        static Task<JsonElement> Stats(IPage p) => p.EvaluateAsync<JsonElement>("() => globalThis.ultimaGraphicsStats()");
        await WaitAsync(async () => (await Stats(page)).GetProperty("characters").GetInt32() >= 3,
            "the page's model loader fills the scene with the characters", 90_000);
        var start = (await Stats(page)).GetProperty("player");
        await page.Locator("#game-canvas").ClickAsync();
        // The posture keys reach the engine and the dressed avatar follows: C crouches, Z lies down, and each returns.
        await WaitAsync(async () => (await page.EvaluateAsync<JsonElement>("() => game.models.status()")).GetProperty("skinPreview").GetString() == "ready",
            "the player wears the dressed avatar", 60_000);
        Check((await Stats(page)).GetProperty("outfit").GetString() == "long-sleeve", "the address dresses the avatar in the long-sleeve file", "");
        // The crouch channel is the body's drop in metres; the prone channel is a weight from 0 to 1.
        foreach (var (key, channel, name, reached) in new[] { ("KeyC", 0, "crouch", .1), ("KeyZ", 1, "prone", .9) })
        {
            await page.Keyboard.PressAsync(key);
            await WaitAsync(async () => (await Stats(page)).GetProperty("posture")[channel].GetDouble() > reached, $"{key} takes the {name} posture", 20_000);
            if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } directory)
            {
                await page.WaitForTimeoutAsync(600);
                await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"posture-{name}.png") });
            }
            await page.Keyboard.PressAsync(key);
            await WaitAsync(async () => (await Stats(page)).GetProperty("posture")[channel].GetDouble() < .02, $"{key} again stands up from {name}", 30_000);
        }
        // G dances: an authored clip poses the dressed avatar until the player walks on.
        await page.Keyboard.PressAsync("KeyG");
        await WaitAsync(async () => (await Stats(page)).GetProperty("poseWeight").GetDouble() > .8, "G plays the authored dance on the avatar", 20_000);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } poses)
        {
            await page.WaitForTimeoutAsync(900);
            await page.ScreenshotAsync(new() { Path = Path.Combine(poses, "pose-dance.png") });
        }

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
        // Leaving the conversation, the raise tool and a click on the ground send a world command; the live session
        // brings the edit back to the scene.
        await page.Keyboard.PressAsync("Escape");
        await WaitAsync(async () => !(await Stats(page)).GetProperty("frozen").GetBoolean(), "Escape closes the conversation", 30_000);
        var edits = (await Stats(page)).GetProperty("edits").GetInt32();
        await page.EvaluateAsync("() => window.game.build.mode('raise', { r: 2 })");
        await WaitAsync(async () => (await Stats(page)).GetProperty("buildMode").GetString() == "raise", "the page's tool reaches the scene", 15_000);
        var box = await page.Locator("#game-canvas").BoundingBoxAsync();
        await page.Mouse.ClickAsync((float)(box!.X + box.Width * .5), (float)(box.Y + box.Height * .82));
        await WaitAsync(async () => (await Stats(page)).GetProperty("edits").GetInt32() > edits,
            "a click with the raise tool edits the world through the server", 45_000);
        await page.EvaluateAsync("() => window.game.build.mode('off')");
        // The first tunnel point shows its guide, and leaving the tool removes it.
        await page.EvaluateAsync("() => window.game.build.mode('tunnel')");
        await WaitAsync(async () => (await Stats(page)).GetProperty("buildMode").GetString() == "tunnel", "the tunnel tool reaches the scene", 15_000);
        await page.Mouse.ClickAsync((float)(box.X + box.Width * .5), (float)(box.Y + box.Height * .82));
        await WaitAsync(async () => (await Stats(page)).GetProperty("tunnelGuide").GetInt32() == 1, "the first tunnel point shows its guide", 15_000);
        await page.EvaluateAsync("() => window.game.build.mode('off')");
        await WaitAsync(async () => (await Stats(page)).GetProperty("tunnelGuide").GetInt32() == 0, "leaving the tunnel tool removes the guide", 15_000);
        // Collect mode: a click on the ground at the player's feet plays the dig action, whose hit marker reaches the
        // page (which collects the soil).
        await page.EvaluateAsync("() => window.game.build.mode('collect')");
        await WaitAsync(async () => (await Stats(page)).GetProperty("buildMode").GetString() == "collect", "collect mode reaches the scene", 15_000);
        await page.Mouse.ClickAsync((float)(box.X + box.Width * .5), (float)(box.Y + box.Height * .66));
        await WaitAsync(async () => (await Stats(page)).GetProperty("markers").GetInt32() >= 1, "digging sends the action's hit marker to the page", 30_000);
        await WaitAsync(async () => (await Stats(page)).GetProperty("collected").GetInt32() >= 1,
            "the page tells the scene the soil was collected", 30_000);
        await page.EvaluateAsync("() => window.game.build.mode('off')");
        // V cycles the camera views of the engine: first person, close, and back to the orbit.
        foreach (var (view, label) in new[] { (1, "first"), (2, "close"), (0, "orbit") })
        {
            await page.Keyboard.PressAsync("KeyV");
            await WaitAsync(async () => (await Stats(page)).GetProperty("view").GetInt32() == view, $"V switches to camera view {view}", 15_000);
            if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } directory)
            {
                await page.WaitForTimeoutAsync(800);
                await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"view-{label}.png") });
            }
        }
        var near = (await Stats(page)).GetProperty("player");
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE") is { Length: > 0 } capture) await page.ScreenshotAsync(new() { Path = capture });
        Check(errors.IsEmpty, "no page errors on the game page", errors);
        Log(new { scenario = "graphics-host", start = start.ToString(), near = near.ToString() });
    }
}
