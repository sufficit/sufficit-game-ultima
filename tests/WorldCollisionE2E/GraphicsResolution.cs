using Microsoft.Playwright;
using static BrowserTest;

internal static class GraphicsResolution
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 640 } });
        var errors = TrackErrors(page);
        if (GraphicsRenderer) await page.AddInitScriptAsync("""
            if (!localStorage.getItem('ultima.graphics-live.v1'))
                localStorage.setItem('ultima.graphics-live.v1', '0|normal|0|1|{"bloom":25}');
            """);
        await page.GotoAsync(GameUrl());
        await WaitAsync(() => page.EvaluateAsync<bool>("async () => !!(await window.game?.playerState?.())"), "Player ready");
        var build = await CheckBuildAsync(page);
        await OpenPanel();
        var slider = page.GetByLabel("Resolução da cena");
        await slider.PressAsync("ArrowRight");
        await page.GetByText("Salvo neste navegador.", new() { Exact = true }).WaitForAsync();
        await CheckScale(.5);
        await page.SetViewportSizeAsync(880, 600);
        await CheckScale(.5);
        await page.ReloadAsync();
        await CheckScale(.5);
        await OpenPanel();
        Check(await slider.InputValueAsync() == "50", "Saved resolution is loaded into the panel");
        await page.GetByRole(AriaRole.Button, new() { Name = "Restaurar ajustes" }).ClickAsync();
        await page.GetByText("Salvo neste navegador.", new() { Exact = true }).WaitForAsync();
        Check(await slider.InputValueAsync() == "45", "Reset selects automatic resolution");
        if (GraphicsRenderer)
        {
            await CheckScale(1);
            Check(await page.EvaluateAsync<string>("() => localStorage.getItem('ultima.graphics-live.v1')") ==
                """0|normal|0|1|{"bloom":25}""", "Reset preserves settings used by Babylon");
        }
        Check(errors.IsEmpty, "No page errors", errors);
        Log(new { build, graphics = GraphicsRenderer, resized = true, reloaded = true, reset = true });

        async Task OpenPanel()
        {
            await page.GetByRole(AriaRole.Button, new() { Name = "Abrir painel do jogo" }).ClickAsync();
            await page.GetByRole(AriaRole.Button, new() { Name = "Gráficos", Exact = true }).ClickAsync();
        }

        Task CheckScale(double scale) => WaitAsync(() => page.EvaluateAsync<bool>("""
            s => {
                const c = document.querySelector('#game-canvas');
                return c?.clientWidth > 0 && c.width === Math.round(c.clientWidth * devicePixelRatio * s)
                    && c.height === Math.round(c.clientHeight * devicePixelRatio * s);
            }
            """, scale), $"Canvas uses {scale:P0} of native resolution");
    }
}
