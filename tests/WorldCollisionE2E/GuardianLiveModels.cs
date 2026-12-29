using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

/// <summary>
/// A player asks the Guardian for a barrel, then for a taller one, while a second player watches. Both pages must
/// show each change without reloading. The language model's answers are fixed; the interface, API, Sculta and
/// Sufficit.Graphics are real. ULTIMA_REAL_AI=1 uses the browser's CPU model instead of fixed answers, and
/// ULTIMA_REAL_AI=server uses the provider configured on the game server. Needs ULTIMA_SITE, ULTIMA_GARDEN_API (server with ULTIMA_SCULTA_MCP) and WebGPU.
/// </summary>
internal static class GuardianLiveModels
{
    private const string Id = "guardian.barril";
    private static readonly bool HostedAi = Environment.GetEnvironmentVariable("ULTIMA_REAL_AI") == "server";
    private static readonly bool RealAi = HostedAi || Environment.GetEnvironmentVariable("ULTIMA_REAL_AI") == "1";

    internal static async Task RunAsync(IBrowser browser)
    {
        var site = Loopback("ULTIMA_SITE");
        var api = Loopback("ULTIMA_GARDEN_API").AbsoluteUri.TrimEnd('/');
        using var client = new HttpClient { BaseAddress = new Uri(api) };
        await using var playerContext = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 1100, Height = 700 } });
        await using var watcherContext = await browser.NewContextAsync(new() { ViewportSize = new() { Width = 640, Height = 400 } });
        var player = await OpenAsync(playerContext);
        var watcher = await OpenAsync(watcherContext);

        if (RealAi && !HostedAi)
        {
            await player.EvaluateAsync("() => { void game.aiCpu.load(); }");
            await WaitAsync(async () =>
            {
                var state = await player.EvaluateAsync<string>("() => game.aiCpu.status().state");
                Check(state is not ("error" or "stalled" or "unsupported"), "The real model loads.", state);
                return state == "ready";
            }, "The real model becomes ready.", 900_000, 1000);
            Log(new { realModel = await player.EvaluateAsync<string>("() => game.aiCpu.status().model") });
        }
        await WaitAsync(() => player.EvaluateAsync<bool>("async () => !!(await game.teleportToGuardian())"), "The Guardian is reachable.");
        // The teleport is local: the server may refuse the first pose (too_fast) and accept a later one.
        await WaitAsync(() => player.EvaluateAsync<bool>("""
            async api => {
                const response = await fetch(api + '/v1/game/state', { headers: { 'X-Game-Token': game.live.token() } });
                const { me } = await response.json();
                return !!me && Math.hypot(me.x, me.z + 12) <= 1;
            }
            """, api), "The server accepted the position near the Guardian.", 30_000, 500);
        await player.Locator("#game-canvas").FocusAsync();
        await player.Locator(".ultima-hint").GetByText("para conversar").WaitForAsync();
        await player.Keyboard.PressAsync("e");
        var dialog = player.GetByRole(AriaRole.Dialog, new() { Name = "Conversa com a Guardiã" });
        var send = Button(dialog, "Enviar para a Guardiã");
        var confirm = Button(dialog, "Aplicar alteração");
        await Assertions.Expect(send).ToBeEnabledAsync(new() { Timeout = 30_000 });

        await AskAsync("crie um barril", "create_model", new
        {
            name = "barril",
            parts = new object[]
            {
                new { shape = "barrel", width = .7, height = .9, depth = .7, color = "#8B5A2B", material = "wood" },
                new { shape = "ring", width = .7, height = .05, depth = .7, y = .2, color = "#55565A", material = "metal" },
                new { shape = "ring", width = .7, height = .05, depth = .7, y = .65, color = "#55565A", material = "metal" },
            },
        });
        Check(await PlacedUidAsync() is null, "Nothing is built before the player confirms.");
        await confirm.ClickAsync();
        await WaitAsync(async () => await PlacedUidAsync() is not null, "The server placed the barrel.");
        var uid = (await PlacedUidAsync())!;
        // A real model chooses its own proportions; the edit is then measured against them.
        var start = RealAi ? await HeightAsync(uid) : .9;
        await ShowsAsync(uid, start, "created");

        await AskAsync("deixe o barril 50 cm mais alto", "reshape_model",
            new { asset = Id, dimension = "height", operation = "add", value = .5 });
        await confirm.ClickAsync();
        await ShowsAsync(uid, start + .5, "taller");
        foreach (var page in new[] { player, watcher })
            Check(await page.EvaluateAsync<bool>("() => window.liveModelMarker === true"), "The page was never reloaded.");
        Log(new { guardianLiveModels = true, uid, heights = new[] { start, start + .5 }, players = 2, realAi = RealAi });
        await player.Keyboard.PressAsync("Escape");
        await dialog.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
        if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } views)
            await player.ScreenshotAsync(new() { Path = Path.Combine(views, "live-model-world.png") });

        async Task<IPage> OpenAsync(IBrowserContext context)
        {
            var page = await context.NewPageAsync();
            page.PageError += (_, error) => Console.WriteLine("page error: " + error);
            page.Console += (_, message) =>
            {
                if (message.Type is "error" or "warning") Console.WriteLine($"console {message.Type}: {message.Text}");
            };
            page.Response += (_, response) =>
            {
                if (response.Status >= 400) _ = LogFailureAsync(response);
            };
            await page.AddInitScriptAsync(RealAi ? """
                document.addEventListener('DOMContentLoaded', () => {
                    const generate = game.aiCpu.garden;
                    window.guardianOutputs = [];
                    game.aiCpu.garden = async (...args) => {
                        const output = await generate(...args);
                        window.guardianOutputs.push(JSON.stringify(output));
                        return output;
                    };
                }, { once: true });
                """ : """
                document.addEventListener('DOMContentLoaded', () => {
                    game.aiCpu.status = () => ({ state: 'ready', modelKey: 'lfm350' });
                    game.aiCpu.garden = (...args) => { window.guardianInput = JSON.stringify(args); return window.guardianReply; };
                }, { once: true });
                """);
            await page.GotoAsync(new Uri(site, "?renderer=graphics&rede=0" + (HostedAi ? "" : "&guardian=local") + "&api=" + Uri.EscapeDataString(api)).AbsoluteUri);
            await WaitAsync(() => page.EvaluateAsync<bool>("() => document.documentElement.dataset.graphicsGame === 'ready'"),
                "The Graphics scene starts.", 120_000);
            await WaitAsync(() => page.EvaluateAsync<bool>("() => !!game.live.token()"), "The page joins the local server.");
            await page.EvaluateAsync("() => { window.liveModelMarker = true; }");
            return page;
        }

        async Task AskAsync(string text, string tool, object arguments)
        {
            if (HostedAi)
            {
                await dialog.Locator("#dialog-input").FillAsync(text);
                var clock = System.Diagnostics.Stopwatch.StartNew();
                var response = await player.RunAndWaitForResponseAsync(() => send.ClickAsync(),
                    item => item.Request.Method == "POST" && item.Url.EndsWith("/v1/game/garden/dialog", StringComparison.Ordinal),
                    new() { Timeout = 120_000 });
                var body = await response.TextAsync();
                Log(new { text, status = response.Status, ms = clock.ElapsedMilliseconds, body });
                using var answer = JsonDocument.Parse(body);
                Check(answer.RootElement.TryGetProperty("model", out var model) &&
                    model.TryGetProperty("asset", out _) == (tool == "reshape_model"), "The hosted AI proposed the expected model change.", body);
                await confirm.WaitForAsync();
                return;
            }
            if (RealAi)
            {
                await player.EvaluateAsync("() => { window.guardianOutputs = []; }");
                await dialog.Locator("#dialog-input").FillAsync(text);
                await send.ClickAsync();
                try
                {
                    await WaitAsync(async () => await confirm.IsVisibleAsync()
                        || (await dialog.InnerTextAsync()).Contains("Aproxime-se de mim", StringComparison.Ordinal)
                        || await player.EvaluateAsync<bool>("() => window.guardianOutputs.length > 0 && game.aiCpu.status().state === 'ready'")
                            && await send.IsEnabledAsync(), "The real model answers.", 600_000, 1000);
                }
                finally
                {
                    Log(new { text, at = DateTime.Now, dialog = await dialog.InnerTextAsync(), outputs = await player.EvaluateAsync<string[]>("() => window.guardianOutputs"),
                        events = await player.EvaluateAsync<string>("() => JSON.stringify(game.aiCpu.debug().events.slice(-4))") });
                }
                Check(await confirm.IsVisibleAsync(), "The real model produced a proposal.", await dialog.InnerTextAsync());
                Check(await player.EvaluateAsync<bool>("tool => window.guardianOutputs.some(output => output.includes(tool))", tool),
                    "The real model called the expected tool.", tool);
                return;
            }
            await player.EvaluateAsync("reply => { window.guardianReply = reply; }", JsonSerializer.Serialize(new
            {
                calls = new[] { new { id = "call-" + tool, type = "function",
                    function = new { name = tool, arguments = JsonSerializer.Serialize(arguments) } } },
            }));
            await dialog.Locator("#dialog-input").FillAsync(text);
            await send.ClickAsync();
            await confirm.WaitForAsync();
            Check(await player.EvaluateAsync<bool>("tool => window.guardianInput.includes(tool)", tool),
                "The model was offered the tool it called.", tool);
        }

        async Task ShowsAsync(string uid, double height, string moment)
        {
            foreach (var (page, who) in new[] { (player, "player"), (watcher, "watcher") })
            {
                await WaitAsync(() => page.EvaluateAsync<bool>("""
                    async ({ uid, height, anyWidth }) => {
                        const box = (await ultimaGraphicsStats())?.placementBounds?.[uid];
                        return !!box && Math.abs(box[4] - box[1] - height) < .02 && (anyWidth || Math.abs(box[3] - box[0] - .7) < .02);
                    }
                    """, new { uid, height, anyWidth = RealAi }), $"The {who} sees the barrel {height} m tall.", 20_000);
                if (Environment.GetEnvironmentVariable("ULTIMA_CAPTURE_VIEWS") is { Length: > 0 } directory)
                    await page.ScreenshotAsync(new() { Path = Path.Combine(directory, $"live-model-{moment}-{who}.png") });
            }
        }

        static async Task LogFailureAsync(IResponse response)
        {
            var body = "";
            try { body = await response.TextAsync(); }
            catch (PlaywrightException) { }
            Console.WriteLine($"{DateTime.Now:HH:mm:ss} HTTP {response.Status}: {response.Request.Method} {response.Url} {body} <- {response.Request.PostData}");
        }

        async Task<double> HeightAsync(string uid)
        {
            const string read = "async uid => { const box = (await ultimaGraphicsStats())?.placementBounds?.[uid]; return box ? box[4] - box[1] : 0; }";
            await WaitAsync(async () => await player.EvaluateAsync<double>(read, uid) > 0, "The new model is drawn.", 20_000);
            return await player.EvaluateAsync<double>(read, uid);
        }

        async Task<string?> PlacedUidAsync()
        {
            using var map = JsonDocument.Parse(await client.GetStringAsync("/v1/game/map"));
            return map.RootElement.GetProperty("placements").EnumerateArray()
                .Where(item => item.GetProperty("asset").GetString() is { } asset && (RealAi ? asset.StartsWith("guardian.", StringComparison.Ordinal) : asset == Id))
                .Select(item => item.GetProperty("uid").GetString()).SingleOrDefault();
        }
    }

    private static ILocator Button(ILocator root, string name) =>
        root.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    internal static Uri Loopback(string key) =>
        Uri.TryCreate(Environment.GetEnvironmentVariable(key), UriKind.Absolute, out var uri) && uri.IsLoopback
            ? uri : throw new InvalidOperationException($"{key} must be a loopback URL.");
}
