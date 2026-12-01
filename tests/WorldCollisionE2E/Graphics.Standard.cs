using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Graphics
{
    // The standard profile takes its pacing and render size from the engine (WorldFramePacing).
    private static async Task CheckStandardAsync(IBrowser browser, bool software)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 960, Height = 640 } });
        var errors = TrackErrors(page);
        await page.GotoAsync(GameUrl(forceWebGl: true) + "&gfx=padrao");
        await CheckBuildAsync(page);
        await WaitAsync(async () => (await ReadAsync<MapState?>(page, "() => window.game?.build?.state?.()"))?.Chunks >= 25,
            "cena padrão indisponível", 25_000);
        await page.WaitForTimeoutAsync(2000);
        var status = await ReadAsync<JsonElement>(page, "() => game.graphicsStatus()");
        var pixels = await RenderAsync<double>(page, """
            () => { const engine = BABYLON.EngineStore.LastCreatedScene.getEngine(); return engine.getRenderWidth() * engine.getRenderHeight(); }
            """);
        var scale = status.GetProperty("resolutionScale").GetDouble();
        var target = status.GetProperty("targetFps");
        Check(status.GetProperty("style").GetString() == "padrao" && (software
                ? scale == 1 && target.ValueKind == JsonValueKind.Null
                : scale is 1 or .85 or .70 && target.GetDouble() is 60 or 90 && pixels <= 1280 * 720 * 1.01),
            "the standard profile paces within the engine pixel budget", new { status, pixels, software });
        Check(errors.IsEmpty, "erros de página no perfil padrão", errors);
        await page.CloseAsync();
    }
}
