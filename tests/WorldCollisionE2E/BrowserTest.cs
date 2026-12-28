using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using Microsoft.Playwright;

internal static class BrowserTest
{
    internal static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    internal static bool MainThread { get; } = Environment.GetEnvironmentVariable("ULTIMA_MODE") == "main";
    internal static string Mode => MainThread ? "main" : "worker";

    /// <summary>The run draws with the Sufficit.Graphics scene (ULTIMA_RENDERER=graphics): helpers read its probes.</summary>
    internal static bool GraphicsRenderer => Environment.GetEnvironmentVariable("ULTIMA_RENDERER") == "graphics";

    internal static string GameUrl(bool forceWebGl = false)
    {
        var site = Environment.GetEnvironmentVariable("ULTIMA_SITE") ?? "https://sufficit.github.io/sufficit-game-ultima/";
        var url = new UriBuilder(site)
        {
            Query = "live=0&rede=0&api=http%3A%2F%2F127.0.0.1%3A19999" +
                (MainThread ? "&render=main" : "") + (forceWebGl || MainThread ? "&gpu=0" : "") +
                // ULTIMA_RENDERER=graphics runs the scenario on the Sufficit.Graphics path of the game page.
                (Environment.GetEnvironmentVariable("ULTIMA_RENDERER") is { Length: > 0 } renderer ? "&renderer=" + renderer : BabylonRenderer)
        };
        return url.Uri.AbsoluteUri;
    }

    /// <summary>Names Babylon.js in an address: the exit ?renderer=babylon, and what a scenario that reads the
    /// Babylon.js scene asks for, since the deployment's default became Sufficit.Graphics.</summary>
    internal const string BabylonRenderer = "&renderer=babylon";

    /// <summary>The renderer of a scenario that runs on both: the one under test (ULTIMA_RENDERER), else Babylon.js.</summary>
    internal static string RendererQuery => GraphicsRenderer ? "&renderer=graphics" : BabylonRenderer;

    internal static async Task<string?> CheckBuildAsync(IPage page)
    {
        var build = await page.Locator("meta[name=ultima-build]").GetAttributeAsync("content");
        var expected = Environment.GetEnvironmentVariable("ULTIMA_BUILD");
        Check(string.IsNullOrEmpty(expected) || build == expected, "build publicado esperado", new { build, expected });
        return build;
    }

    internal static ConcurrentQueue<string> TrackErrors(IPage page)
    {
        var errors = new ConcurrentQueue<string>();
        page.PageError += (_, error) => errors.Enqueue(error);
        if (WaitScale > 1) page.SetDefaultTimeout(30_000 * WaitScale);
        if (GraphicsRenderer)
        {
            page.PageError += (_, error) => Console.WriteLine($"page error: {error}");
            page.Console += (_, message) =>
            {
                if (message.Type is "error" or "warning") Console.WriteLine($"console {message.Type}: {message.Text}");
            };
        }
        return errors;
    }

    /// <summary>
    /// Starts the Graphics scene at its lightest saved settings (ULTIMA_LIGHT_SCENE=1): half resolution, sparse near
    /// grass and no projected shadows. Software WebGPU needs seconds per frame at the defaults. Call before navigating.
    /// </summary>
    internal static async Task LightenSceneAsync(IPage page)
    {
        if (!GraphicsRenderer || Environment.GetEnvironmentVariable("ULTIMA_LIGHT_SCENE") != "1") return;
        await page.AddInitScriptAsync("""
            try {
                localStorage.setItem('ultima.graphics-live.v1',
                    '50|normal|0|0|' + JSON.stringify({ graphicsGrassDensity: 0, graphicsGrassNear: 20, graphicsShadows: 0 }));
            } catch { /* A document without storage keeps the defaults. */ }
            """);
    }

    internal static async Task<T> ReadAsync<T>(IPage page, string expression, object? arg = null, IWorker? worker = null)
    {
        // O conversor de EvaluateAsync exige construtor sem parâmetros para objetos.
        // Uma serialização por lote permite usar registros posicionais no C#.
        var script = $"async arg => JSON.stringify((await ({expression})(arg)) ?? null)";
        var data = worker is null
            ? await page.EvaluateAsync<string>(script, arg)
            : await worker.EvaluateAsync<string>(script, arg);
        return JsonSerializer.Deserialize<T>(data, Json)!;
    }

    internal static Task<T> RenderAsync<T>(IPage page, string expression, object? arg = null) =>
        ReadAsync<T>(page, expression, arg, MainThread ? null : page.Workers[0]);

    internal static int LoadTimeoutMs(int defaultTries) =>
        250 * (int.TryParse(Environment.GetEnvironmentVariable("ULTIMA_WAIT_TRIES"), out var tries) && tries > 0 ? tries : defaultTries);

    // Software WebGPU draws a few frames per second at best, so its runs stretch every wait (ULTIMA_WAIT_SCALE).
    internal static readonly int WaitScale =
        int.TryParse(Environment.GetEnvironmentVariable("ULTIMA_WAIT_SCALE"), out var scale) && scale > 0 ? scale : 1;

    /// <summary>Logs the Graphics scene's statistics, to tell a slow run from a wrong one.</summary>
    internal static async Task LogGraphicsStatsAsync(IPage page, string moment)
    {
        if (GraphicsRenderer)
            Console.WriteLine($"stats {moment}: {await page.EvaluateAsync<string>("async () => JSON.stringify(await globalThis.ultimaGraphicsStats?.() ?? null)")}");
    }

    internal static async Task WaitAsync(Func<Task<bool>> condition, string description, int timeoutMs = 60_000, int intervalMs = 250)
    {
        var clock = Stopwatch.StartNew();
        while (clock.ElapsedMilliseconds < timeoutMs * WaitScale)
        {
            if (await condition()) return;
            await Task.Delay(intervalMs);
        }
        throw new InvalidOperationException(description);
    }

    internal static void Check(bool passed, string description, object? evidence = null)
    {
        if (!passed)
            throw new InvalidOperationException(evidence is null ? description : $"{description}: {JsonSerializer.Serialize(evidence, Json)}");
    }

    internal static void Log(object value) => Console.WriteLine(JsonSerializer.Serialize(value, Json));
}
