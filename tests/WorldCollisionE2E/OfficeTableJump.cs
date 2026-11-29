using Microsoft.Playwright;
using static BrowserTest;

internal static class OfficeTableJump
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
            localStorage.setItem('ultima.posicao.v1:office:http://127.0.0.1:19999',
                JSON.stringify({ x: 6.65, z: 4.50, ry: Math.PI }));
            """);
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        await page.GotoAsync(url.Uri.AbsoluteUri);
        var build = await CheckBuildAsync(page);
        await WaitAsync(async () =>
            await ReadAsync<string?>(page, "async () => (await game.models.status())?.skinPreview") == "ready",
            "The default avatar is ready for the table test.");
        await page.Locator("#game-canvas").FocusAsync();
        var start = await RenderAsync<double[]>(page, Position);
        Check(Math.Abs(start[0] - 6.65) < .01 && Math.Abs(start[2] - 4.50) < .01, "The approach starts in front of the coffee table.", start);

        await page.Keyboard.DownAsync("s");
        try { await page.WaitForTimeoutAsync(400); }
        finally { await page.Keyboard.UpAsync("s"); }
        var beforeJump = await RenderAsync<double[]>(page, Position);
        Check(beforeJump[2] is > 4.53 and < 4.62, "Walking into the tabletop still stops at the side.", beforeJump);

        var frames = new List<double[]>();
        await page.Keyboard.DownAsync("s");
        try
        {
            await page.Keyboard.PressAsync("Space");
            for (var i = 0; i < 30; i++)
            {
                await page.WaitForTimeoutAsync(20);
                frames.Add(await RenderAsync<double[]>(page, Position));
                if (frames[^1][2] >= 5.10) break;
            }
        }
        finally { await page.Keyboard.UpAsync("s"); }
        await page.WaitForTimeoutAsync(550);
        var landed = await RenderAsync<double[]>(page, Position);
        var apex = frames.Max(frame => frame[1]);
        Log(new { build, mode = Mode, start, apex, landed });
        const double tabletop = .416;
        Check(apex > tabletop + .10 && landed[2] is > 4.9 and < 5.5 &&
            landed[1] is > tabletop - .035 and < tabletop + .04,
            "The jump settles on the coffee tabletop.", new { apex, landed });

        var sole = await RenderAsync<double>(page, """
            () => {
                const scene = BABYLON.EngineStore.LastCreatedScene;
                const boots = scene.meshes.find(mesh => mesh.material?.name === 'outfit-boots');
                boots.skeleton.prepare(true);
                const vertices = boots.getPositionData(true, false);
                const matrix = boots.computeWorldMatrix(true), point = BABYLON.Vector3.Zero();
                let lowest = Infinity;
                for (let i = 0; i < vertices.length; i += 3) {
                    BABYLON.Vector3.TransformCoordinatesFromFloatsToRef(vertices[i], vertices[i+1], vertices[i+2], matrix, point);
                    lowest = Math.min(lowest, point.y);
                }
                return lowest;
            }
            """);
        Check(Math.Abs(sole - tabletop) < .025, "The rendered boots rest at the tabletop.", sole);

        await page.Keyboard.PressAsync("Space");
        var secondApex = landed[1];
        for (var i = 0; i < 24; i++)
        {
            await page.WaitForTimeoutAsync(26);
            secondApex = Math.Max(secondApex, (await RenderAsync<double[]>(page, Position))[1]);
        }
        await page.WaitForTimeoutAsync(350);
        var secondLanding = await RenderAsync<double[]>(page, Position);
        Check(secondApex > landed[1] + .45 && Math.Abs(secondLanding[1] - landed[1]) < .02,
            "The avatar can jump again from the tabletop and land at the same height.", new { secondApex, secondLanding });

        await page.Keyboard.DownAsync("w");
        try
        {
            await WaitAsync(async () => (await RenderAsync<double[]>(page, Position))[2] < 4.41,
                "The player can walk off the table.", timeoutMs: 3500, intervalMs: 30);
        }
        finally { await page.Keyboard.UpAsync("w"); }
        await page.WaitForTimeoutAsync(650);
        var floor = await RenderAsync<double[]>(page, Position);
        Check(Math.Abs(floor[1] - start[1]) < .025 && errors.IsEmpty, "The player returns to floor height.", new { floor, errors });
        Log(new { build, mode = Mode, secondApex, secondLanding, sole, floor });
    }
}
