using System.Runtime.InteropServices.JavaScript;
using System.Text.Json;
using Ultima.Environments;
using Sufficit.Graphics.WebGpu;
using Ultima.Terrain.Graphics;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static GraphicsGameScene? _graphicsScene;
    private static WebGpuRenderer? _graphicsRenderer;

    /// <summary>
    /// Starts the Sufficit.Graphics scene on <paramref name="canvas"/> (an OffscreenCanvas in the rendering worker).
    /// <paramref name="hostModuleUrl"/> is the absolute URL of the library's worker host module.
    /// <paramref name="lampScale"/> and <paramref name="lampDayRatio"/> override the garden lanterns' light while
    /// calibrating; NaN keeps the scene's defaults. <paramref name="features"/> are the player's switches (GraphicsFeatures).
    /// <paramref name="mechanics"/> is the set the environment states; empty keeps the set of its kind (garden or room).
    /// <paramref name="terrain"/> is the environment's terrain settings, which place the guide and the
    /// companion; empty keeps the garden's places.
    /// <paramref name="rulesAndItems"/> is what the environment changes in the rules and items; empty changes nothing.
    /// </summary>
    [JSExport]
    internal static async Task StartGraphics(JSObject canvas, string hostModuleUrl, double width, double height, double pixelRatio,
        bool gpuTiming, string assetBase, double epochMs, string authoredScene, string profile, double lampScale, double lampDayRatio,
        int features, string? mechanics, string? terrain, string? rulesAndItems)
    {
        var authored = authoredScene.Length == 0 ? null :
            JsonSerializer.Deserialize(authoredScene, EnvironmentJson.Default.SceneSettings);
        if (authoredScene.Length > 0 && authored?.IsValid() != true)
            throw new InvalidDataException("Invalid authored environment.");
        // The environment names its mechanics; one that names none takes the room's set or the garden's.
        var content = authored is null ? WorldGardenContent.Create() : WorldRoomContent.Create();
        if (authored is not null) content = content with { Cast = authored.Place(content.Cast) };
        if (!string.IsNullOrEmpty(mechanics))
            content = content with { Mechanics = JsonSerializer.Deserialize(mechanics, EnvironmentJson.Default.WorldMechanics) ?? content.Mechanics };
        if (!string.IsNullOrEmpty(terrain))
        {
            var settings = JsonSerializer.Deserialize(terrain, EnvironmentJson.Default.TerrainSettings);
            if (settings?.IsValid() != true) throw new InvalidDataException("Invalid terrain environment.");
            content = content with { Cast = settings.Place(content.Cast) };
        }
        if (!string.IsNullOrEmpty(rulesAndItems))
        {
            var changes = JsonSerializer.Deserialize(rulesAndItems, EnvironmentJson.Default.ContentSettings);
            if (changes?.IsValid() != true) throw new InvalidDataException("Invalid environment rules or items.");
            content = changes.Apply(content);
        }
        WorldContent.Use(content);
        var scene = new GraphicsGameScene(_world, _player, authored) { AssetBase = assetBase };
        if (double.IsFinite(epochMs)) scene.WorldEpochMs = epochMs;
        if (double.IsFinite(lampScale)) scene.LampScale = (float)lampScale;
        if (double.IsFinite(lampDayRatio)) scene.LampDayRatio = (float)lampDayRatio;
        if (authored is null) _ = scene.ScatterSceneryAsync();
        else
        {
            if (profile.Length > 0) scene.SetProfile(profile);
            await scene.BuildInteriorAsync(authored);
        }
        var renderer = await WebGpuRenderer.CreateAsync(canvas, hostModuleUrl, GraphicsGameScene.OptionsFor(gpuTiming, castScene: authored?.Cast is not null, (GraphicsFeatures)features), seconds =>
        {
            scene.Advance(seconds);
            return ValueTask.CompletedTask;
        });
        await renderer.ResizeAsync(width, height, pixelRatio);
        scene.Attach(renderer);
        await renderer.LoadAsync(scene.Scene, frameCamera: false);
        scene.SetViewport(width, height);
        (_graphicsScene, _graphicsRenderer) = (scene, renderer);
    }

    /// <summary>Renderer statistics as JSON (see GraphicsGameScene.StatsJson), or null before the renderer starts.</summary>
    [JSExport]
    internal static async Task<string?> GraphicsStats() =>
        _graphicsRenderer is { } renderer && _graphicsScene is { } scene ? scene.StatsJson(await renderer.StatsAsync()) : null;

    /// <summary>Hands the decoded ground material tiles to the scene (js/graphics-ground-tiles.js).</summary>
    [JSExport]
    internal static void GraphicsGroundTiles(byte[] tiles, int tileSize) => _graphicsScene?.UseGroundTiles(tiles, tileSize);

    /// <summary>Hands the decoded eye image to the scene (js/graphics-eye-image.js).</summary>
    [JSExport]
    internal static void GraphicsEyeImage(byte[] rgba) => _graphicsScene?.UseEyeImage(rgba);

    /// <summary>Registers workshop GLB bytes after the page verifies their catalog hash.</summary>
    [JSExport]
    internal static Task<bool> GraphicsRegisterAsset(string id, byte[] bytes, double size) =>
        _graphicsScene?.RegisterAssetAsync(id, bytes, size) ?? Task.FromResult(false);

    /// <summary>Applies the host's grass and lighting preferences to the current scene.</summary>
    [JSExport]
    internal static bool ApplyGraphicsOptions(int density, int near, int shadows, int ambient, int occlusion, int features, int sharpness, int bloom, int depthOfField) =>
        _graphicsScene?.ApplyGraphicsOptions(density, near, shadows, ambient, occlusion, features, sharpness, bloom, depthOfField) ?? false;

    /// <summary>Hands live world updates to the scene, see GraphicsGameScene.ApplyWorldAsync.</summary>
    [JSExport]
    internal static Task GraphicsWorld(string kind, string json) => _graphicsScene?.ApplyWorldAsync(kind, json) ?? Task.CompletedTask;

    /// <summary>The player's [x, z, yaw], for the live session.</summary>
    [JSExport]
    internal static double[] GraphicsPose() => _graphicsScene?.Pose ?? [];

    /// <summary>The pointer over the view for the collection preview, see GraphicsGameScene.Hover.</summary>
    [JSExport]
    internal static void GraphicsHover(double x, double y, double aspect) => _graphicsScene?.Hover(x, y, aspect);

    /// <summary>One input from the page's input bridge, see GraphicsGameScene.Input.</summary>
    [JSExport]
    internal static void GraphicsInput(string method, string argsJson) => _graphicsScene?.Input(method, argsJson);

    /// <summary>A click on the view with the current tool, see GraphicsGameScene.Click.</summary>
    [JSExport]
    internal static string GraphicsClick(double x, double y, double aspect) => _graphicsScene?.Click(x, y, aspect) ?? "";

    /// <summary>Answers a window.game question as JSON, see GraphicsGameScene.Query.</summary>
    [JSExport]
    internal static string GraphicsQuery(string method, string argsJson) => _graphicsScene?.Query(method, argsJson) ?? "null";

    /// <summary>The push gauge of the held load, see GraphicsGameScene.PushGauge; empty when none is held.</summary>
    [JSExport]
    internal static double[] GraphicsPushGauge() => _graphicsScene?.PushGauge() ?? [];

    /// <summary>The world HUD's sample as JSON, see GraphicsGameScene.HudSample.</summary>
    [JSExport]
    internal static string GraphicsHud() => _graphicsScene?.HudSample() ?? "";

    /// <summary>The scene's pending events for the page, see GraphicsGameScene.DrainEvents.</summary>
    [JSExport]
    internal static string GraphicsEvents() => _graphicsScene?.DrainEvents() ?? "";

    /// <summary>The game page's periodic tick, see GraphicsGameScene.Tick.</summary>
    [JSExport]
    internal static double[] GraphicsTick() => _graphicsScene?.Tick() ?? [];

    [JSExport]
    internal static void ResizeGraphics(double width, double height, double pixelRatio)
    {
        _graphicsScene?.SetViewport(width, height);
        _graphicsRenderer?.ResizeAsync(width, height, pixelRatio);
    }

    /// <summary>
    /// The device pixel ratio the scene draws at for a CSS viewport: the engine's rule for the native ratio and the
    /// scene's scale (0: automatic, the Standard pixel budget), see WorldSceneResolution.
    /// </summary>
    [JSExport]
    internal static double GraphicsPixelRatio(double width, double height, double dpr, double scale) =>
        WorldSceneResolution.Ratio(width, height, dpr, scale);

    [JSExport]
    internal static void GraphicsKey(string code, bool down) => _graphicsScene?.Key(code, down);

    [JSExport]
    internal static void GraphicsDrag(double dx, double dy) => _graphicsScene?.Drag(dx, dy);

    [JSExport]
    internal static void GraphicsWheel(double delta) => _graphicsScene?.Wheel(delta);
}
