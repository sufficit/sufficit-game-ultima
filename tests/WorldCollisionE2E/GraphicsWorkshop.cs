using System.Security.Cryptography;
using Microsoft.Playwright;
using static BrowserTest;

internal static class GraphicsWorkshop
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var page = await browser.NewPageAsync();
        var url = new UriBuilder(GameUrl());
        var query = System.Web.HttpUtility.ParseQueryString(url.Query);
        query["renderer"] = "graphics";
        url.Query = query.ToString();
        var asset = await page.APIRequest.GetAsync(new Uri(url.Uri, "assets/prop.stump.glb").AbsoluteUri);
        Check(asset.Ok, "Workshop fixture GLB available");
        var bytes = await asset.BodyAsync();
        var sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes));
        const string id = "gen.workshop-test";
        await page.RouteAsync("**/v1/assets", r => r.FulfillAsync(new()
        {
            Json = new { assets = new[] { new { id, file = "fixture.glb", sha256, scaleM = 2 } } },
            Headers = new Dictionary<string, string> { ["Access-Control-Allow-Origin"] = "*" }
        }));
        await page.RouteAsync("**/v1/assets/fixture.glb*", r => r.FulfillAsync(new()
        {
            BodyBytes = bytes, ContentType = "model/gltf-binary",
            Headers = new Dictionary<string, string> { ["Access-Control-Allow-Origin"] = "*" }
        }));
        await page.GotoAsync(url.Uri.AbsoluteUri);
        await WaitAsync(() => page.EvaluateAsync<bool>("""
            async id => !!(await globalThis.ultimaGraphicsStats?.())?.scatter?.[id]
            """, id), "Workshop verifies, registers and scatters the catalog GLB", 120000);
        Check(await page.EvaluateAsync<bool>("() => game.glb.register('gen.invalid', new Uint8Array(4), {})") == false,
            "Invalid GLB returns false");
        await page.EvaluateAsync("id => game.applyWorldOp({kind:'place',uid:'fixture',asset:id,x:2,z:2,scale:1,rot:0})", id);
        await WaitAsync(() => page.EvaluateAsync<bool>("""
            async () => {
                const b = (await ultimaGraphicsStats()).placementBounds.fixture;
                return !!b && Math.abs(Math.max(b[3]-b[0], b[4]-b[1], b[5]-b[2]) - 2) < .01;
            }
            """), "Placed workshop asset has the size supplied by the catalog");
        Check(await page.EvaluateAsync<bool>("""
            async id => {
                const status = await game.glb.status();
                return status.instances[id] === 1 && status.loaded.includes(id + ' (runtime)') && (await game.glb.get(id))?.id === id;
            }
            """, id), "The build list offers the workshop asset and counts its placement");
        await page.CloseAsync();

        var fallback = await browser.NewPageAsync();
        await fallback.RouteAsync("**/graphics-worker.js*", async route =>
        {
            var original = await route.FetchAsync();
            await route.FulfillAsync(new() { ContentType = "text/javascript",
                Body = "Object.defineProperty(navigator,'gpu',{value:{requestAdapter:async()=>null}});\n" + await original.TextAsync() });
        });
        await fallback.GotoAsync(url.Uri.AbsoluteUri);
        await fallback.WaitForURLAsync("**/*renderer=babylon*", new() { Timeout = 120000 });
        await WaitAsync(() => fallback.EvaluateAsync<bool>("async () => !!(await window.game?.playerState?.())"),
            "WebGL player ready after WebGPU adapter refusal", 120000);
        Check(fallback.Url.Contains("gpu=0") && fallback.Url.Contains("rede=0"), "Fallback keeps session options and selects WebGL");
        Log(new { workshop = true, size = 2, webGlFallback = true });
    }
}
