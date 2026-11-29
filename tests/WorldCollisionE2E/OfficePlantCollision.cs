using Microsoft.Playwright;
using static BrowserTest;

internal static class OfficePlantCollision
{
    private const string Position = """
        () => BABYLON.EngineStore.LastCreatedScene.getTransformNodeByName('player').position.asArray()
        """;

    internal static async Task RunAsync(IBrowser browser)
    {
        var url = new UriBuilder(GameUrl(forceWebGl: true));
        url.Path = url.Path.TrimEnd('/') + "/environments/";
        url.Query = url.Query.TrimStart('?') + "&id=office";
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 800, Height = 600 } });
        await context.AddInitScriptAsync("""
            {
                const key = 'ultima.posicao.v1:office:http://127.0.0.1:19999';
                const inside = new URL(location.href).searchParams.has('inside');
                localStorage.setItem(key, JSON.stringify({ x: inside ? 7.98 : 7.08, z: -.32, ry: 0 }));
            }
            """);
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        await page.GotoAsync(url.Uri.AbsoluteUri);
        var build = await CheckBuildAsync(page);
        await ReadyAsync(page);
        var start = await RenderAsync<double[]>(page, Position);
        Check(Math.Abs(start[0] - 7.08) < .01 && Math.Abs(start[2] + .32) < .01, "The approach starts beside the east planter.", start);
        await page.Locator("#game-canvas").FocusAsync();
        await page.Keyboard.DownAsync("a");
        try { await page.WaitForTimeoutAsync(1300); }
        finally { await page.Keyboard.UpAsync("a"); }
        await page.WaitForTimeoutAsync(350);
        var stop = await RenderAsync<double[]>(page, Position);
        var evidence = new { build, mode = Mode, start, stop };
        Log(evidence);
        Check(stop[0] is > 7.20 and < 7.35 && Math.Abs(stop[2] + .32) < .02,
            "The full plant stops the dressed avatar before its foliage.", evidence);

        url.Query = url.Query.TrimStart('?') + "&inside=1";
        await page.GotoAsync(url.Uri.AbsoluteUri);
        await ReadyAsync(page);
        var restored = await RenderAsync<double[]>(page, Position);
        Check(Math.Abs(restored[0]) < .02 && Math.Abs(restored[2] - 5.0) < .02,
            "A saved pose inside a planter falls back to the office entrance.", restored);
        Check(errors.IsEmpty, "Browser errors during the planter regression.", errors);
        Log(new { build, mode = Mode, restored });
    }

    private static Task ReadyAsync(IPage page) => WaitAsync(async () =>
        await ReadAsync<string?>(page, "async () => (await game.models.status())?.skinPreview") == "ready",
        "The default avatar skin is ready.");
}
