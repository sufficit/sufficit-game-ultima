using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// An authored scene as the first page: the catalog holds only the office and names it as the default. The first page must open
/// the office and keep the session options (docs/PLAN-ONE-GAME-MECHANICS.md, blocker 3 of the friction run).
/// </summary>
internal static class SceneFirst
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 } });
        var errors = TrackErrors(page);
        await page.RouteAsync("**/environments.json", async route =>
        {
            var response = await route.FetchAsync();
            var catalog = JsonNode.Parse(await response.TextAsync())!;
            var environments = catalog["environments"]!.AsArray();
            foreach (var terrain in environments.Where(entry => entry?["terrain"] is not null).ToList())
                environments.Remove(terrain);
            catalog["defaultEnvironment"] = "office";
            await route.FulfillAsync(new() { Response = response, Body = catalog.ToJsonString() });
        });
        // The test's file server has no fallback for application routes; the published site answers them with the page.
        var home = GameUrl(forceWebGl: true);
        await page.RouteAsync(new Regex(@"/environments\?"), async route =>
        {
            var index = await route.FetchAsync(new() { Url = home });
            await route.FulfillAsync(new() { ContentType = "text/html", Body = await index.TextAsync() });
        });

        await page.GotoAsync(home, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        await page.WaitForURLAsync(new Regex(@"/environments\?"), new() { Timeout = 120_000 });
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(page.Url).Query);
        Check(query["id"] == "office" && query["world"] is null && query["live"] == "0" && query["rede"] == "0",
            "the first page opens the default scene and keeps the session options", page.Url);
        await page.GetByRole(AriaRole.Heading, new() { Name = "Escritório", Exact = true }).WaitForAsync(new() { Timeout = 120_000 });
        await WaitAsync(async () => await page.EvaluateAsync<string?>(
            "async () => window.game?.coreId ? await game.coreId() : null") is not null, "the engine starts in the office", 120_000);
        Check(errors.IsEmpty, "a catalog without terrain raises no page error", errors);
        await page.CloseAsync();
        Log(new { scenario = "scene-first" });
    }
}
