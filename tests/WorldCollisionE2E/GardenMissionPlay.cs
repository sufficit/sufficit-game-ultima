using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// Plays the first mission against an isolated game server (ULTIMA_GARDEN_API): request, gathering, planting by a click
/// on the ground, reload, reward. Gathering enters through the bag's bridge; the backpack scenario covers its clicks.
/// </summary>
internal static class GardenMissionPlay
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var api = new Uri(Environment.GetEnvironmentVariable("ULTIMA_GARDEN_API")
            ?? throw new InvalidOperationException("Set ULTIMA_GARDEN_API to an isolated local server."));
        Check(api.IsLoopback, "The mission scenario edits the world: only a local server is accepted.");
        using var client = new HttpClient { BaseAddress = api };
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 900, Height = 560 } });
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        await LightenSceneAsync(page);
        var url = new UriBuilder(Environment.GetEnvironmentVariable("ULTIMA_SITE")!)
        {
            Query = (GraphicsRenderer ? "" : "render=main&gpu=0&") + "rede=0&api=" + Uri.EscapeDataString(api.AbsoluteUri.TrimEnd('/')) + RendererQuery
        }.Uri.AbsoluteUri;
        var card = page.Locator(".ultima-mission");
        ILocator Choice(string name) => page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });
        Task ShowsAsync(string text) => card.GetByText(text).WaitForAsync(new() { Timeout = 60_000 * WaitScale });

        await page.GotoAsync(url, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await card.WaitForAsync(new() { Timeout = 120_000 * WaitScale });
        await ShowsAsync("Procure a Guardiã");
        await TalkAsync(page);
        await Choice("Posso ajudar no jardim?").ClickAsync();
        await page.GetByText("Quero um canteiro novo").First.WaitForAsync();
        await page.Keyboard.PressAsync("Escape");
        await ShowsAsync("0 de 3");

        foreach (var (id, kind) in new[] { ("m-soil", "soil"), ("m1", "object"), ("m1", "object"), ("m2", "object") })
            await CollectAsync(page, id, kind);
        await ShowsAsync("2 de 3");
        await CollectAsync(page, "m3", "object");
        await ShowsAsync("Plante flores");

        await WaitAsync(() => page.EvaluateAsync<bool>("() => !!game.live.token()"), "The page joins the game server.");
        var before = await FlowersAsync(client);
        await card.GetByRole(AriaRole.Button, new() { Name = "Plantar flores" }).ClickAsync();
        await PlantAsync(page, 560, 430);
        await ShowsAsync("Volte e conte à Guardiã.");
        Check(await FlowersAsync(client) == before + 1, "One click plants exactly one flower bed in the shared world.");

        await page.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await card.WaitForAsync(new() { Timeout = 120_000 * WaitScale });
        await ShowsAsync("Volte e conte à Guardiã.");
        await TalkAsync(page);
        await Choice("Plantei as flores.").ClickAsync();
        await page.GetByText("Leve este broche").First.WaitForAsync();
        await page.Keyboard.PressAsync("Escape");
        await ShowsAsync("Missão concluída!");
        if (Environment.GetEnvironmentVariable("ULTIMA_SHOT") is { Length: > 0 } shot)
            await page.ScreenshotAsync(new() { Path = shot, Timeout = 60_000 * WaitScale });
        await card.GetByRole(AriaRole.Button, new() { Name = "Fechar" }).ClickAsync();
        await card.WaitForAsync(new() { State = WaitForSelectorState.Detached });

        await page.ReloadAsync(new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await WaitAsync(() => page.EvaluateAsync<bool>("() => !!window.game?.live?.token?.()"), "The page joins again.", 120_000);
        Check(await card.CountAsync() == 0, "A dismissed mission stays closed after a reload.");
        Check(await page.EvaluateAsync<int>("async () => (await game.backpack.read()).filter(e => e.item === 'Broche da Guardiã').length") == 1,
            "The reward is in the bag exactly once.");
        Check(errors.IsEmpty, "The page raised no errors.", errors);
        Log(new { scenario = "garden-mission", passed = true });
    }

    /// <summary>Clicks the ground once planting is on and nothing covers the point; a failure reports what the click met.</summary>
    private static async Task PlantAsync(IPage page, int x, int y)
    {
        await WaitAsync(() => page.EvaluateAsync<bool>("async () => (await game.build.state()).mode === 'place'"), "Planting mode turns on.");
        await WaitAsync(() => page.EvaluateAsync<bool>("([x, y]) => document.elementFromPoint(x, y)?.id === 'game-canvas'", new[] { x, y }),
            "The ground under the click is not covered.");
        await page.EvaluateAsync("""
            () => {
                window.missionClicks = [];
                for (const type of ['pointerdown', 'pointerup']) window.addEventListener(type, e => window.missionClicks.push(
                    { type, target: e.target?.id || e.target?.className, prevented: e.defaultPrevented, input: e.timeStamp, handled: performance.now() }), true);
            }
            """);
        try
        {
            var response = await page.RunAndWaitForResponseAsync(() => page.Mouse.ClickAsync(x, y),
                answer => answer.Url.EndsWith("/v1/game/command", StringComparison.Ordinal) &&
                    answer.Request.PostData?.Contains("flora.flowers", StringComparison.Ordinal) == true, new() { Timeout = 60_000 * WaitScale });
            Check(response.Status == 200, "The server accepts the flowers.", await response.TextAsync());
            Log(new { plantingClick = await page.EvaluateAsync<string>("() => JSON.stringify(window.missionClicks)") });
        }
        catch (TimeoutException)
        {
            var evidence = await page.EvaluateAsync<string>("""
                async () => JSON.stringify({ clicks: window.missionClicks, build: await game.build.state(),
                    notices: [...document.querySelectorAll('.sui-snackbar-host')].map(e => e.innerText) })
                """);
            if (Environment.GetEnvironmentVariable("ULTIMA_SHOT") is { Length: > 0 } shot)
                await page.ScreenshotAsync(new() { Path = shot, Timeout = 60_000 * WaitScale });
            throw new InvalidOperationException("The click on the ground sent no planting command: " + evidence);
        }
    }

    private static async Task TalkAsync(IPage page)
    {
        await WaitAsync(() => page.EvaluateAsync<bool>("() => game.teleportToGuardian()"), "The Guardian is reachable.");
        await page.Locator("#game-canvas").FocusAsync();
        await page.Locator(".ultima-hint").GetByText("para conversar").WaitForAsync(new() { Timeout = 60_000 * WaitScale });
        await page.Keyboard.PressAsync("e");
    }

    private static Task CollectAsync(IPage page, string id, string kind) => page.EvaluateAsync(
        "([id, kind]) => game.backpack.collect({ id, kind, item: 'Pedra', x: 30, z: 30 }, null)", new[] { id, kind });

    private static async Task<int> FlowersAsync(HttpClient client)
    {
        using var map = JsonDocument.Parse(await client.GetStringAsync("/v1/game/map"));
        var root = map.RootElement.TryGetProperty("map", out var inner) ? inner : map.RootElement;
        return root.GetProperty("placements").EnumerateArray().Count(item => item.GetProperty("asset").GetString() == "flora.flowers");
    }
}
