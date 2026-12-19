using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// The deployment's default renderer (docs/PLAN-GRAPHICS-RENDERER.md, checkpoint 10). Opened without a renderer, the
/// game page starts the Sufficit.Graphics scene and asks for none of the Babylon.js scene files; <c>render=main</c>
/// and <c>gpu=0</c> keep Babylon.js. Without a WebGPU adapter the page reloads onto Babylon.js: at once when the
/// page's own adapter is refused, when the scene reports the failure when only the worker's is. It needs no WebGPU:
/// the adapters are answered the way GraphicsWorkshop refuses the worker's.
/// </summary>
internal static class RendererDefault
{
    // What navigator.gpu.requestAdapter() answers on the page: null refuses the adapter, {} lends one.
    private const string PageAdapter = "Object.defineProperty(navigator,'gpu',{value:{requestAdapter:async()=>ADAPTER}});";
    private const string WorkerAdapterRefused = "Object.defineProperty(navigator,'gpu',{value:{requestAdapter:async()=>null}});\n";

    private static bool IsBabylonScene(string path) =>
        Path.GetFileName(path) is "game-core.js" or "game-worker.js" or "babylon.js";

    private static bool Asked(IEnumerable<string> requested, string file) =>
        requested.Any(path => path.EndsWith("/js/" + file, StringComparison.Ordinal));

    private static async Task<(IPage Page, ConcurrentQueue<string> Requested)> OpenAsync(
        IBrowser browser, string url, string? pageAdapter, bool refuseWorkerAdapter)
    {
        var page = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 640, Height = 360 } });
        var requested = new ConcurrentQueue<string>();
        // Everything the page asks for, before and after the reload onto Babylon.js.
        page.Context.Request += (_, request) =>
        {
            if (Uri.TryCreate(request.Url, UriKind.Absolute, out var uri)) requested.Enqueue(uri.AbsolutePath);
        };
        if (pageAdapter is not null)
            await page.AddInitScriptAsync(PageAdapter.Replace("ADAPTER", pageAdapter));
        if (refuseWorkerAdapter)
        {
            await page.RouteAsync("**/js/graphics-worker.js*", async route =>
            {
                var original = await route.FetchAsync();
                await route.FulfillAsync(new()
                {
                    ContentType = "text/javascript",
                    Body = WorkerAdapterRefused + await original.TextAsync()
                });
            });
        }
        await page.GotoAsync(url, new() { WaitUntil = WaitUntilState.DOMContentLoaded });
        return (page, requested);
    }

    private static async Task ReloadOntoBabylonAsync(IPage page)
    {
        await page.WaitForURLAsync("**/*renderer=babylon*", new() { Timeout = 120_000 });
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(page.Url).Query);
        Check(query["renderer"] == "babylon" && query["gpu"] == "0" && query["live"] == "0" && query["rede"] == "0",
            "the page reloads onto Babylon.js with WebGL and keeps the session options", page.Url);
    }

    // A page that must start Babylon.js although an adapter answers on the page: it asks for the scene file first.
    private static async Task StartsBabylonAsync(IBrowser browser, string url, string file, string description)
    {
        var (page, requested) = await OpenAsync(browser, url, "({})", refuseWorkerAdapter: false);
        await WaitAsync(() => Task.FromResult(Asked(requested, file)), description, 120_000);
        Check(!Asked(requested, "graphics-worker.js"), description + ": no Sufficit.Graphics scene", "");
        await page.CloseAsync();
    }

    internal static async Task RunAsync(IBrowser browser)
    {
        var site = new Uri(Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/");
        const string options = "?live=0&rede=0";
        // 1. No renderer in the address, an adapter on the page and none in the worker.
        var clock = Stopwatch.StartNew();
        var (page, requested) = await OpenAsync(browser, new Uri(site, options).AbsoluteUri, "({})", refuseWorkerAdapter: true);
        Check(await page.Locator("meta[name=ultima-renderer]").GetAttributeAsync("content") == "graphics",
            "the deployment names Sufficit.Graphics as the default renderer", "");
        await WaitAsync(() => Task.FromResult(Asked(requested, "graphics-worker.js")),
            "the page starts the Sufficit.Graphics scene", 120_000);
        var beforeTheReload = requested.ToList();
        Check(!beforeTheReload.Any(IsBabylonScene), "the Graphics default asks for no Babylon.js scene file", beforeTheReload);
        await ReloadOntoBabylonAsync(page);
        var workerRefusalMs = clock.ElapsedMilliseconds;
        await page.CloseAsync();
        // 2. No adapter on the page either.
        clock.Restart();
        var (withoutAdapter, noAdapterRequests) = await OpenAsync(browser, new Uri(site, options).AbsoluteUri, "null", refuseWorkerAdapter: false);
        await ReloadOntoBabylonAsync(withoutAdapter);
        var pageRefusalMs = clock.ElapsedMilliseconds;
        Check(!Asked(noAdapterRequests, "graphics-worker.js"), "without an adapter the page starts no Graphics scene", "");
        await withoutAdapter.CloseAsync();
        // 3. The exits that need no failure.
        await StartsBabylonAsync(browser, new Uri(site, options + BabylonRenderer).AbsoluteUri, "game-worker.js",
            "?renderer=babylon starts the Babylon.js worker");
        await StartsBabylonAsync(browser, new Uri(site, options + "&gpu=0").AbsoluteUri, "game-worker.js",
            "gpu=0 keeps Babylon.js and its worker");
        await StartsBabylonAsync(browser, new Uri(site, options + "&render=main").AbsoluteUri, "game-core.js",
            "render=main keeps Babylon.js on the main thread");
        Log(new { scenario = "renderer-default", workerRefusalMs, pageRefusalMs });
    }
}
