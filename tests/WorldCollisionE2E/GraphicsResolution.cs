using Microsoft.Playwright;
using System.Text.Json;
using static BrowserTest;

internal static class GraphicsResolution
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 640 } });
        var errors = TrackErrors(page);
        string? startupFailure = null;
        page.Console += (_, message) =>
        {
            if (message.Text.StartsWith("[Graphics]", StringComparison.Ordinal)) startupFailure = message.Text;
        };
        if (GraphicsRenderer) await page.AddInitScriptAsync("""
            if (!localStorage.getItem('ultima.graphics-live.v1'))
                localStorage.setItem('ultima.graphics-live.v1', '0|normal|0|1|{"bloom":25}');
            """);
        await page.GotoAsync(GameUrl());
        await WaitAsync(() => page.EvaluateAsync<bool>("async () => !!(await window.game?.playerState?.())"), "Player ready");
        var build = await CheckBuildAsync(page);
        if (GraphicsRenderer) Check(new Uri(page.Url).Query.Contains("renderer=graphics", StringComparison.Ordinal),
            "The Graphics renderer started without falling back to Babylon", new { page.Url, startupFailure });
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
        if (GraphicsRenderer)
        {
            await ChangeSceneOptionsAsync(page);
            await page.ReloadAsync();
            await CheckScale(.5);
            await PinNoonAsync(page);
            await WaitAsync(async () => await SceneHasOptionsAsync(page, customized: true), "Saved scene settings reached Graphics after reload");
            await OpenPanel();
            await ExpandSceneOptionsAsync(page);
            Check(await page.GetByLabel("Densidade da grama").InputValueAsync() == "0" &&
                await page.GetByLabel("Intensidade da luz ambiente").InputValueAsync() == "0",
                "Saved scene options are loaded into the panel");
        }
        await page.GetByRole(AriaRole.Button, new() { Name = "Restaurar ajustes" }).ClickAsync();
        await page.GetByText("Salvo neste navegador.", new() { Exact = true }).WaitForAsync();
        Check(await slider.InputValueAsync() == "45", "Reset selects automatic resolution");
        if (GraphicsRenderer)
        {
            // Automatic is the native ratio while the view fits the Standard pixel budget, which this viewport does.
            await CheckScale(1);
            await page.SetViewportSizeAsync(1920, 1080);
            await CheckBudget();
            await WaitAsync(async () => await SceneHasOptionsAsync(page, customized: false), "Reset restores scene defaults in Graphics");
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

        // Automatic keeps the Standard pixel budget: a 1920 × 1080 view at device pixel ratio 1 draws at 1280 × 720.
        Task CheckBudget() => WaitAsync(() => page.EvaluateAsync<bool>("""
            () => {
                const c = document.querySelector('#game-canvas');
                const pixels = 1280 * 720;
                return c?.clientWidth > 0 && Math.abs(c.width * c.height - pixels) <= pixels * 0.01
                    && Math.abs(c.width / c.height - c.clientWidth / c.clientHeight) < 0.02;
            }
            """), "Canvas keeps the Standard pixel budget at 1920 × 1080");

        Task CheckScale(double scale) => WaitAsync(() => page.EvaluateAsync<bool>("""
            s => {
                const c = document.querySelector('#game-canvas');
                return c?.clientWidth > 0 && c.width === Math.round(c.clientWidth * devicePixelRatio * s)
                    && c.height === Math.round(c.clientHeight * devicePixelRatio * s);
            }
            """, scale), $"Canvas uses {scale:P0} of native resolution");
    }

    private static async Task ChangeSceneOptionsAsync(IPage page)
    {
        await PinNoonAsync(page);
        await WaitAsync(async () => await SceneHasOptionsAsync(page, customized: false), "Default grass and light settings reached Graphics");
        await ExpandSceneOptionsAsync(page);
        await SetAsync("Densidade da grama", "Home", "graphicsGrassDensity", 0);
        await SetAsync("Alcance da grama", "Home", "graphicsGrassNear", 20);
        await SetAsync("Sombras projetadas", "Space", "graphicsShadows", 0);
        await SetAsync("Intensidade da luz ambiente", "Home", "graphicsAmbient", 0);
        await SetAsync("Oclusão de contato (SSAO)", "End", "graphicsOcclusion", 100);
        await SetAsync("Nitidez", "End", "graphicsSharpness", 100);
        await SetAsync("Intensidade do brilho", "End", "graphicsBloomStrength", 200);
        await SetAsync("Profundidade de campo", "End", "graphicsDepthOfField", 100);
        await WaitAsync(async () => await SceneHasOptionsAsync(page, customized: true), "Live grass and lighting options reached Graphics");

        async Task SetAsync(string label, string key, string option, int level)
        {
            await page.GetByLabel(label, new() { Exact = true }).PressAsync(key);
            await WaitAsync(() => page.EvaluateAsync<bool>(
                "({ option, level }) => JSON.parse(localStorage.getItem('ultima.graphics-live.v1').split('|')[4])[option] === level",
                new { option, level }), $"Saved {label}");
        }
    }

    private static async Task PinNoonAsync(IPage page)
    {
        await WaitAsync(() => page.EvaluateAsync<bool>("() => typeof globalThis.ultimaGraphicsWorld === 'function'"), "Graphics diagnostics ready");
        var noon = new DateTimeOffset(2026, 12, 21, 15, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        await page.EvaluateAsync("epoch => globalThis.ultimaGraphicsWorld('time', String(epoch))", noon);
    }

    private static async Task ExpandSceneOptionsAsync(IPage page)
    {
        var dialog = page.GetByRole(AriaRole.Dialog, new() { Name = "Gráficos" });
        await dialog.GetByText("Efeitos", new() { Exact = true }).ClickAsync();
        await dialog.GetByText("Terreno e vegetação", new() { Exact = true }).ClickAsync();
        await dialog.GetByText("Iluminação e sombras", new() { Exact = true }).ClickAsync();
    }

    private static async Task<bool> SceneHasOptionsAsync(IPage page, bool customized)
    {
        var stats = await ReadAsync<JsonElement>(page, "() => globalThis.ultimaGraphicsStats?.()");
        if (stats.ValueKind != JsonValueKind.Object || !stats.TryGetProperty("grassRange", out var range)) return false;
        var near = range.GetDouble();
        var divisions = stats.GetProperty("grassDivisions").GetInt32();
        var shadows = stats.GetProperty("shadowPassEnabled").GetBoolean();
        var ambient = stats.GetProperty("environmentIntensity").GetDouble();
        var hemisphere = stats.GetProperty("hemisphereIntensity").GetDouble();
        var occlusion = stats.GetProperty("ambientOcclusion").GetDouble();
        var sharpness = stats.GetProperty("sharpness").GetDouble();
        var bloom = stats.GetProperty("bloom").GetDouble();
        var depthOfField = stats.GetProperty("depthOfField").GetDouble();
        return customized
            ? near < 10 && divisions == 13 && !shadows && ambient == 0 && hemisphere == 0 && occlusion == 1 && sharpness == 1 && Math.Abs(bloom - .1) < .001 && depthOfField == 1
            : near > 15 && divisions == 17 && shadows && ambient > 0 && hemisphere > 0 && occlusion == 0 && sharpness == 0 && Math.Abs(bloom - .05) < .001 && depthOfField == 0;
    }
}
