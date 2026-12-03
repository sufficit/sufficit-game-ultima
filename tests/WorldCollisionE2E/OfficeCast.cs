using Microsoft.Playwright;
using static BrowserTest;

internal static class OfficeCast
{
    internal static async Task RunAsync(IBrowser browser)
    {
        await using var context = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 1280, Height = 800 } });
        var page = await context.NewPageAsync();
        var errors = TrackErrors(page);
        var fallback = GraphicsRenderer && Environment.GetEnvironmentVariable("ULTIMA_CAST_FALLBACK") == "1";
        var modelRequests = 0;
        await context.RouteAsync("**/assets/characters/innerscene-preview.glb*", async route =>
        {
            Interlocked.Increment(ref modelRequests);
            if (fallback) await route.FulfillAsync(new() { ContentType = "application/octet-stream", Body = "glTF mismatched asset" });
            else await route.ContinueAsync();
        });
        page.Console += (_, message) =>
        {
            if (message.Type == "error" && message.Text.Contains("Sufficit.Graphics: texture", StringComparison.Ordinal))
                errors.Enqueue(message.Text);
        };
        var office = new UriBuilder(GameUrl(forceWebGl: !GraphicsRenderer));
        office.Path = office.Path.TrimEnd('/') + "/environments/";
        office.Query = office.Query.TrimStart('?') + "&id=office";

        // Feed the roster before Blazor finishes booting. A generated image exercises the JPEG texture end to end.
        await page.AddInitScriptAsync("""
            const send = Worker.prototype.postMessage;
            Worker.prototype.postMessage = function (message, ...rest) {
                if (message?.type === 'world' && message.kind === 'cast') globalThis.castToWorker = JSON.parse(message.json);
                return send.call(this, message, ...rest);
            };
            document.addEventListener('DOMContentLoaded', () => {
                const canvas = document.createElement('canvas');
                canvas.width = canvas.height = 24;
                const ctx = canvas.getContext('2d');
                ctx.fillStyle = '#345379';
                ctx.fillRect(0, 0, 24, 24);
                ctx.fillStyle = '#e8b48d';
                ctx.fillRect(8, 5, 8, 13);
                const badge = canvas.toDataURL('image/jpeg');
                canvas.width = canvas.height = 96;
                ctx.fillStyle = '#d6a082';
                ctx.fillRect(18, 14, 61, 57);
                ctx.fillRect(28, 70, 40, 10);
                ctx.fillStyle = '#a83d42';
                ctx.fillRect(40, 68, 16, 5);
                const face = canvas.toDataURL('image/png');
                globalThis.officeCast = {
                    characters: [
                        { id: 'host', name: 'Ana', station: 'reception', state: 'waiting', task: { title: 'Receber' }, profile: { badge, face, skin: 0x98705c, features: { jawWidth: .4, noseProjection: .3 } } },
                        { id: 'desk', name: 'Rui', desk: 0, state: 'working', task: { title: 'Revisar' }, profile: { badge, face } }
                    ],
                    exchanges: []
                };
                game.setCast(officeCast);
            }, { once:true });
            """);
        await page.GotoAsync(office.Uri.AbsoluteUri, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        var build = await CheckBuildAsync(page);
        await WaitAsync(async () => await page.EvaluateAsync<bool>("async graphics => (await game.coreId() === 'graphics') === graphics && !!await game.coreId()", GraphicsRenderer),
            "The authored office is running on the requested renderer.");
        try
        {
            await WaitAsync(async () => await page.EvaluateAsync<bool>("""
                async fallback => {
                    const cast = await game.castStatus();
                    if (cast?.length !== 2) return false;
                    const [host, desk] = cast;
                    const body = member => fallback ? member.rigged && !member.skinned : member.skinned;
                    const near = (member, x, z) => Math.hypot(member.x - x, member.z - z) < .13;
                    return host.id === 'host' && body(host) && host.portrait && !host.seated && host.caption === 'waiting|Receber' &&
                        near(host, -4.21, 4.34) && Math.cos(host.yaw) > .98 &&
                        desk.id === 'desk' && body(desk) && desk.portrait && desk.seated && desk.caption === 'working|Revisar' &&
                        near(desk, -6.8, -3.52) && Math.cos(desk.yaw - Math.PI) > .98;
                }
                """, fallback), "Both actors use the expected body and show the portraits in the right poses.");
        }
        catch (InvalidOperationException error)
        {
            var cast = await page.EvaluateAsync<string>("async () => JSON.stringify(await game.castStatus())");
            throw new InvalidOperationException($"{error.Message} Cast: {cast}", error);
        }
        if (GraphicsRenderer)
        {
            Check(modelRequests == 1, "The cast shares one download of its anatomical asset.", modelRequests);
            Check(await page.EvaluateAsync<bool>("""
                () => {
                    const [host, desk] = globalThis.castToWorker.characters;
                    return !desk.profile.face && host.profile.features.jawWidth === .4 && host.profile.features.noseProjection === .3 &&
                        desk.profile.features.jawWidth < 0 && desk.profile.features.lipFullness > 0;
                }
                """), "Portrait measurements reach the worker and explicit face controls take precedence.");
        }
        if (Environment.GetEnvironmentVariable("ULTIMA_CAST_CAPTURE") is { Length: > 0 } capture)
        {
            if (GraphicsRenderer)
            {
                await page.EvaluateAsync("() => game.probe('setPlayerPose', -4.21, .03, 7.3)");
                await page.EvaluateAsync("() => game.cycleCameraView()");
                await page.WaitForFunctionAsync("async () => (await game.cameraState())?.view === 1");
                await page.WaitForTimeoutAsync(350);
            }
            await page.ScreenshotAsync(new() { Path = capture });
        }
        await page.EvaluateAsync("""
            () => game.setCast({characters: [{ ...officeCast.characters[0], task: { title: 'Atender' } }]})
            """);
        await WaitAsync(async () => await page.EvaluateAsync<bool>("""
            async () => {
                const cast = await game.castStatus();
                return cast?.length === 1 && cast[0].id === 'host' && cast[0].caption === 'waiting|Atender';
            }
            """), "A new snapshot removes the missing character and updates the retained caption.");
        Check(errors.IsEmpty, "The office cast produces no browser page errors.", errors);
        Log(new { build, graphics = GraphicsRenderer, reception = true, seated = true, portraits = true, skinned = !fallback, fallback, update = true });
    }
}
