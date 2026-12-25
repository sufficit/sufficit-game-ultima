using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>The conversation of an authored room (content.dialogue): hint, window, buttons, and a player held still meanwhile.</summary>
internal static class RoomTalk
{
    private const int HoldMs = 6_000;

    internal static async Task RunAsync(IBrowser browser)
    {
        await using var context = await browser.NewContextAsync(new()
        {
            ViewportSize = new() { Width = 1280, Height = 800 },
            ServiceWorkers = ServiceWorkerPolicy.Block
        });
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        // No published environment has a conversation yet: give the office one, with the guide beside the spawn point.
        await context.RouteAsync("**/environments.json*", async route =>
        {
            var response = await route.FetchAsync();
            var catalog = JsonNode.Parse(await response.TextAsync())!;
            var office = catalog["environments"]!.AsArray().Single(room => (string?)room?["id"] == "office")!;
            office["mechanics"]!["guide"] = true;
            office["scene"]!["guide"] = new JsonObject { ["x"] = 1.3, ["z"] = 5.0 };
            office["content"] = JsonNode.Parse("""
                { "dialogue": { "guide": { "name": "Clara", "lines": ["Primeira fala.", "Segunda fala."],
                  "topics": [{ "id": "prazo", "prompt": "Qual o prazo?", "reply": "Sexta-feira." }] } } }
                """);
            await route.FulfillAsync(new() { Response = response, Json = catalog });
        });
        var url = new UriBuilder(GameUrl());
        url.Path = url.Path.TrimEnd('/') + "/environments/";
        url.Query = url.Query.TrimStart('?') + "&id=office&gpuTiming=1";
        await LightenSceneAsync(page);
        await page.GotoAsync(url.Uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await CheckBuildAsync(page);

        var hint = page.Locator(".ultima-hint");
        var window = page.GetByRole(AriaRole.Dialog, new() { Name = "Conversa com Clara", Exact = true });
        await WaitAsync(async () => await hint.CountAsync() == 1, "the hint appears beside the guide", 120_000);
        Check((await hint.InnerTextAsync()).Contains("Clara", StringComparison.Ordinal), "the hint names the authored guide");
        await LogGraphicsStatsAsync(page, "beside the guide");

        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.PressAsync("e");
        await WaitAsync(async () => await window.CountAsync() == 1, "E opens the conversation");
        await SeesAsync(window, "Primeira fala.");
        Check(await hint.CountAsync() == 0, "the hint leaves while the window is open");
        await page.ScreenshotAsync(new() { Path = Environment.GetEnvironmentVariable("ULTIMA_SHOT") is { Length: > 0 } shot ? shot : null });

        var held = await HoldForwardAsync(page);
        Check(held < .02, "the player stays still during the conversation", held);
        Check(await window.CountAsync() == 1, "moving keys leave the window open");

        await window.GetByRole(AriaRole.Button, new() { Name = "Qual o prazo?" }).ClickAsync();
        await SeesAsync(window, "Sexta-feira.");
        await window.GetByRole(AriaRole.Button, new() { Name = "Fechar" }).ClickAsync();
        await WaitAsync(async () => await window.CountAsync() == 0, "the close button ends the conversation");

        await WaitAsync(async () => await hint.CountAsync() == 1, "the hint returns");
        await page.Keyboard.PressAsync("e");
        await SeesAsync(window, "Primeira fala.");
        await window.GetByRole(AriaRole.Button, new() { Name = "Continuar" }).ClickAsync();
        await SeesAsync(window, "Segunda fala.");
        await window.GetByRole(AriaRole.Button, new() { Name = "Encerrar" }).ClickAsync();
        await WaitAsync(async () => await window.CountAsync() == 0, "the last line ends the conversation");

        await page.Keyboard.PressAsync("e");
        await WaitAsync(async () => await window.CountAsync() == 1, "E opens it again");
        await page.Keyboard.PressAsync("Escape");
        await WaitAsync(async () => await window.CountAsync() == 0, "Escape closes the conversation");

        // The same keys for the same time must now move the player, or the check above proved nothing.
        var walked = await HoldForwardAsync(page);
        Check(walked > .2, "the player walks again after the conversation", walked);
        Check(errors.IsEmpty, "no page errors", errors.ToArray());
        Log(new { scenario = "room-talk", held, walked });
    }

    private static Task SeesAsync(ILocator window, string text) =>
        WaitAsync(async () => await window.GetByText(text).CountAsync() > 0, $"the window shows: {text}");

    private static async Task<double> HoldForwardAsync(IPage page)
    {
        var from = await ReadAsync<Position>(page, "() => game.playerState()");
        await page.Keyboard.DownAsync("w");
        await Task.Delay(HoldMs);
        await page.Keyboard.UpAsync("w");
        var to = await ReadAsync<Position>(page, "() => game.playerState()");
        return Math.Sqrt(Math.Pow(to.X - from.X, 2) + Math.Pow(to.Z - from.Z, 2));
    }
}
