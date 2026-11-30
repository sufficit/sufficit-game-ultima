using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

// The /graphics/ model preview on the Sufficit Graphics WebGPU renderer: every catalog asset can be selected, a click
// identifies a part, and the page reports the adapter. Without a WebGPU adapter it checks the WebGL fallback instead.
internal static class ModelPreview
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1100, Height = 760 } });
        var errors = TrackErrors(page);
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && !message.Text.Contains("404", StringComparison.Ordinal)) errors.Enqueue(message.Text);
        };
        var site = Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/";
        await page.GotoAsync(new Uri(new Uri(site), "graphics/").AbsoluteUri);
        await WaitAsync(async () => await page.Locator("[data-preview=summary]").CountAsync() > 0, "ficha do modelo", 60_000);
        var buttons = page.Locator(".graphics-preview__models button");
        var models = await buttons.CountAsync();
        Check(models >= 9, "todos os modelos do catálogo", models);

        // The WebGPU probe settles after the summary: wait for the WebGL fallback canvas or the adapter.
        await WaitAsync(async () => await page.Locator(".graphics-preview__canvas").CountAsync() > 0 ||
            await page.Locator("[data-preview=adapter]").CountAsync() > 0, "adaptador WebGPU ou alternativa WebGL", 30_000);
        var webGl = await page.Locator(".graphics-preview__canvas").CountAsync() > 0;
        string? adapter = null, pick = null;
        if (!webGl)
        {
            adapter = await page.Locator("[data-preview=adapter]").InnerTextAsync();
            Check(Regex.IsMatch(adapter, @"WebGPU \(.+\)"), "adaptador informado", adapter);
            // The pine fills the centre of the default framing: a click there hits a part.
            var canvas = page.Locator(".graphics-preview__viewport canvas");
            var box = (await canvas.BoundingBoxAsync())!;
            await page.Mouse.ClickAsync(box.X + box.Width / 2, box.Y + box.Height / 2);
            await WaitAsync(async () => (await page.Locator("[data-preview=pick]").InnerTextAsync()).StartsWith("Peça selecionada", StringComparison.Ordinal),
                "peça identificada pelo clique", 10_000);
            pick = await page.Locator("[data-preview=pick]").InnerTextAsync();
        }

        // Another model replaces the facts and clears the selection.
        var before = await page.Locator("[data-preview=summary]").InnerTextAsync();
        await buttons.Filter(new() { HasText = "Cogumelo" }).ClickAsync();
        await WaitAsync(async () => await page.Locator("[data-preview=summary]").InnerTextAsync() != before, "ficha do segundo modelo", 30_000);
        if (!webGl) Check((await page.Locator("[data-preview=pick]").InnerTextAsync()).StartsWith("Clique", StringComparison.Ordinal),
            "seleção limpa ao trocar de modelo");

        Check(errors.IsEmpty, "erros de página ou de console", errors);
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE") is { Length: > 0 } path)
            await page.ScreenshotAsync(new() { Path = path });
        Log(new { models, webGl, adapter, pick, first = before, second = await page.Locator("[data-preview=summary]").InnerTextAsync() });
    }
}
