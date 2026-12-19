using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static class HostedGuardian
{
    internal static async Task RunAsync(IBrowser browser)
    {
        await using var context = await browser.NewContextAsync();
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        var previewOnly = false;
        var serverOwnsHistory = false;
        await page.RouteAsync("**/v1/game/garden/dialog", async route =>
        {
            using var request = JsonDocument.Parse(route.Request.PostData ?? "{}");
            previewOnly = request.RootElement.TryGetProperty("preview", out var preview) && preview.ValueKind == JsonValueKind.True;
            serverOwnsHistory = !request.RootElement.TryGetProperty("externalHistory", out _);
            if (previewOnly) await route.ContinueAsync();
            else await route.AbortAsync();
        });
        await page.RouteAsync("**/v1/game/garden/edits", route => route.AbortAsync());
        await page.AddInitScriptAsync("""
            document.addEventListener('DOMContentLoaded', () => {
                game.aiCpu.status = () => ({ state: 'ready', modelKey: 'lfm350' });
                game.aiCpu.garden = () => {
                    window.unexpectedLocalGuardian = true;
                    throw Error('Default Guardian must use the server');
                };
            }, { once: true });
            """);
        var url = new UriBuilder(GameUrl(forceWebGl: true))
        {
            Query = (MainThread ? "rede=0&gpu=0&render=main" : "rede=0&gpu=0") + RendererQuery
        };
        if (Environment.GetEnvironmentVariable("ULTIMA_GARDEN_API") is { Length: > 0 } api)
            url.Query = url.Query.TrimStart('?') + "&api=" + Uri.EscapeDataString(api);
        await page.GotoAsync(url.Uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var build = await CheckBuildAsync(page);
        await WaitAsync(() => page.EvaluateAsync<bool>("() => !!window.game?.live?.token()"), "The game connected to the hosted API.");
        try
        {
            await WaitAsync(() => page.EvaluateAsync<bool>("() => game.teleportToGuardian()"), "The Guardian is reachable.");
            await page.Locator("#game-canvas").FocusAsync();
            await page.Locator(".ultima-hint").GetByText("para conversar").WaitForAsync();
            await page.Keyboard.PressAsync("e");
            var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Conversa com a Guardiã" });
            await dialog.Locator("#dialog-input").FillAsync("Proponha colocar uma luminária dois metros à minha frente.");
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Enviar para a Guardiã", Exact = true }).ClickAsync();
            await dialog.GetByText("origem da resposta: IA do servidor", new() { Exact = false }).WaitForAsync();
            await dialog.GetByRole(AriaRole.Button, new() { Name = "Aplicar alteração", Exact = true }).WaitForAsync();
            Check(previewOnly && serverOwnsHistory, "The browser requests a preview with hosted context.");
            Check(!await page.EvaluateAsync<bool>("() => !!window.unexpectedLocalGuardian"), "A ready CPU does not override the server.");
            Check(errors.IsEmpty, "No page errors during the hosted preview.", errors.ToArray());
            Log(new { build, mode = Mode, previewOnly, serverOwnsHistory });
        }
        finally
        {
            await page.EvaluateAsync("""
                () => fetch(game.live.api() + '/v1/game/leave', {
                    method:'POST', headers:{'X-Game-Token':game.live.token(),'Content-Type':'application/json'}, body:'{}'
                })
                """);
        }
    }
}
