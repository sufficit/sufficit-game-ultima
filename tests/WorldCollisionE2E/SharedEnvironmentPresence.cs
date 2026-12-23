using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SharedEnvironmentPresence
{
    internal static async Task RunAsync(IBrowser browser)
    {
        var api = Environment.GetEnvironmentVariable("ULTIMA_API");
        Check(Uri.TryCreate(api, UriKind.Absolute, out var endpoint) && endpoint.IsLoopback,
            "Use a disposable loopback signaling server.");
        var room = "office-" + Guid.NewGuid().ToString("N")[..12];
        var garden = new UriBuilder(GameUrl(forceWebGl: true))
        {
            Query = $"live=0&gpu=0&sala={room}&api={Uri.EscapeDataString(api!)}" +
                (MainThread ? "&render=main" : "") + RendererQuery
        };
        var first = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1100, Height = 720 } });
        var second = await browser.NewPageAsync(new() { ViewportSize = new() { Width = 1100, Height = 720 } });
        var firstErrors = TrackErrors(first);
        var secondErrors = TrackErrors(second);
        await LightenSceneAsync(first);
        await LightenSceneAsync(second);
        await Task.WhenAll(first.GotoAsync(garden.Uri.AbsoluteUri), second.GotoAsync(garden.Uri.AbsoluteUri));
        var build = await CheckBuildAsync(first);
        var firstId = await IdentityAsync(first);
        var secondId = await IdentityAsync(second);
        Check(firstId != secondId, "Each browser has its own peer identity.");

        await SeenAsync(first, secondId);
        await SeenAsync(second, firstId);
        await OpenOfficeAsync(first);
        await WaitAsync(async () => await PositionAsync(second, firstId) is null,
            "The office avatar leaves the garden scene.");
        await WaitAsync(async () => await PositionAsync(first, secondId) is null, "A garden peer stays out of the office.");
        await OpenOfficeAsync(second);
        await SeenAsync(first, secondId);
        await SeenAsync(second, firstId);
        Check(await IdentityAsync(first) == firstId && await IdentityAsync(second) == secondId, "Navigation keeps the players in the same room.");

        await WalkAndCompareAsync(first, second, firstId, "w");
        await WalkAndCompareAsync(second, first, secondId, "s");

        await Button(first, "Abrir painel do jogo").ClickAsync();
        await Button(first, "Ambientes").ClickAsync();
        await Button(first, "Jardim").ClickAsync();
        await WaitAsync(async () => await PositionAsync(second, firstId) is null, "Returning to the garden clears the office avatar.");
        Check(firstErrors.IsEmpty && secondErrors.IsEmpty, "Both players use the room without browser errors",
            new { firstErrors, secondErrors });
        Log(new { build, mode = Mode, graphics = GraphicsRenderer, room, garden = true, office = true, movement = "both ways" });

        async Task<string> IdentityAsync(IPage page)
        {
            // The room is known once the multiplayer rules load from the C# runtime.
            Peer? info = null;
            await WaitAsync(async () => (info = await ReadAsync<Peer>(page, "() => game.net.info()")).Room is not null,
                "The multiplayer room is ready.");
            Check(info!.Room == room, "Expected shared room", info);
            return info.Id;
        }

        async Task OpenOfficeAsync(IPage page)
        {
            await Button(page, "Abrir painel do jogo").ClickAsync();
            await Button(page, "Ambientes").ClickAsync();
            await Button(page, "Escritório").ClickAsync();
            await page.GetByRole(AriaRole.Heading, new() { Name = "Escritório", Exact = true }).WaitForAsync();
            await WaitAsync(async () => await page.EvaluateAsync<string?>("() => window.game?.mode") == Mode &&
                await page.EvaluateAsync<bool>("async graphics => { const id = await game.coreId(); return id != null && (id === 'graphics') === graphics; }",
                    GraphicsRenderer), "The office is ready on the requested renderer.");
        }
    }

    private static ILocator Button(IPage page, string name) =>
        page.GetByRole(AriaRole.Button, new() { Name = name, Exact = true });

    private static async Task WalkAndCompareAsync(IPage player, IPage observer, string id, string key)
    {
        Task<Position> LocalPoseAsync() => ReadAsync<Position>(player, "() => game.playerState()");
        await player.BringToFrontAsync();
        var start = await LocalPoseAsync();
        await player.Locator("#game-canvas").FocusAsync();
        await player.Keyboard.DownAsync(key);
        try
        {
            await WaitAsync(async () =>
            {
                var after = await LocalPoseAsync();
                return double.Hypot(after.X - start.X, after.Z - start.Z) > 1.4;
            }, "The office player walks using the test key.", 15_000);
        }
        finally { await player.Keyboard.UpAsync(key); }

        // Bring the receiving canvas to the foreground so its render loop can settle the remote pose.
        await observer.BringToFrontAsync();
        Position? local = null, remote = null;
        try
        {
            await WaitAsync(async () =>
            {
                local = await LocalPoseAsync();
                remote = await PositionAsync(observer, id);
                return remote is { Rigged: true } &&
                    double.Hypot(local.X - remote.X, local.Z - remote.Z) < .16 &&
                    Math.Abs(Math.IEEERemainder(local.Ry - remote.Ry, Math.Tau)) < .18 &&
                    double.Hypot(remote.X - start.X, remote.Z - start.Z) > .5;
            }, "The other player sees the rigged avatar at the same office position and heading.", 15_000);
        }
        catch (InvalidOperationException error)
        {
            throw new InvalidOperationException($"{error.Message} Start: {start}. Local: {local}. Remote: {remote}.", error);
        }
    }

    private static Task<Position?> PositionAsync(IPage page, string id)
    {
        if (GraphicsRenderer)
            return ReadAsync<Position?>(page, "id => window.game?.probe('remotePose', id)", id);
        if (!MainThread && page.Workers.Count == 0) return Task.FromResult<Position?>(null);
        return RenderAsync<Position?>(page, """
            id => {
                const scene = globalThis.BABYLON?.EngineStore.LastCreatedScene;
                const actor = scene?.getTransformNodeByName('remote-' + id);
                return actor?.isEnabled() ? { x: actor.position.x, z: actor.position.z, ry: actor.rotation.y,
                    rigged: actor.metadata?.modelId === 'character.wanderer' } : null;
            }
            """, id);
    }

    private static async Task SeenAsync(IPage page, string id)
    {
        try
        {
            await WaitAsync(async () => await PositionAsync(page, id) is { Rigged: true },
                "Both players see the rigged avatar in the same environment.");
        }
        catch (InvalidOperationException error)
        {
            var network = await page.EvaluateAsync<string>("() => JSON.stringify(game.net.debug())");
            var rendered = await PositionAsync(page, id);
            throw new InvalidOperationException($"{error.Message} Network: {network}. Avatar: {rendered}.", error);
        }
    }
}
