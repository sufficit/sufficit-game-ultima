using System.Runtime.Versioning;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;
using Sufficit.Graphics;
using Sufficit.Graphics.WebGpu;
using Ultima.Terrain.Graphics;

namespace Ultima.Pages;

/// <summary>
/// The game scene drawn with Sufficit.Graphics (docs/PLAN-GRAPHICS-RENDERER.md). By default a dedicated worker draws it
/// on an OffscreenCanvas (js/graphics-worker.js); <c>?render=main</c> draws it here on the main thread.
/// </summary>
[SupportedOSPlatform("browser")]
public partial class GraphicsGame : IAsyncDisposable
{
    private GraphicsGameScene? _main;
    private Scene? _scene;
    private ElementReference _canvas;
    private IJSObjectReference? _module;
    private bool _onMainThread;
    private WebGpuViewOptions _options = GraphicsGameScene.OptionsFor(false);
    private WebGpuRenderer? _renderer;
    private DotNetObjectReference<GraphicsGame>? _self;
    private bool _ready;
    private string? _unavailable;

    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;
    [Inject] private Ultima.Browser.LiveGame Live { get; set; } = default!;
    [Inject] private Ultima.Models.ModelLoader Models { get; set; } = default!;

    private readonly CancellationTokenSource _lifetime = new();

    protected override void OnInitialized()
    {
        var query = new Uri(Navigation.Uri).Query;
        _onMainThread = query.Contains("render=main", StringComparison.Ordinal);
        if (!_onMainThread) return;
        _options = GraphicsGameScene.OptionsFor(query.Contains("gpuTiming=1", StringComparison.Ordinal));
        _main = new GraphicsGameScene(Ultima.Terrain.BrowserExports.World, Ultima.Terrain.BrowserExports.Player) { AssetBase = Navigation.BaseUri };
        _ = _main.ScatterSceneryAsync();
        if (System.Web.HttpUtility.ParseQueryString(query).Get("at") is { } at && double.TryParse(at, out var epoch))
            _main.WorldEpochMs = epoch;
        if (System.Web.HttpUtility.ParseQueryString(query).Get("lampScale") is { } lamp &&
            float.TryParse(lamp, System.Globalization.CultureInfo.InvariantCulture, out var scale))
            _main.LampScale = scale;
        if (System.Web.HttpUtility.ParseQueryString(query).Get("lampDayRatio") is { } day &&
            float.TryParse(day, System.Globalization.CultureInfo.InvariantCulture, out var dayRatio))
            _main.LampDayRatio = dayRatio;
        if (System.Web.HttpUtility.ParseQueryString(query).Get("light") is { } light &&
            light.Split(',').Select(v => double.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : double.NaN).ToArray()
                is [var sun, var hemisphere, var environment, var gamma] && double.IsFinite(sun + hemisphere + environment + gamma))
            (_main.SunScale, _main.HemisphereScale, _main.EnvironmentScale, _main.LightGamma) = (sun, hemisphere, environment, gamma);
        _scene = _main.Scene;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
        // The live session draws the shared world here: on the main thread directly, otherwise through the worker.
        Live.View = new Ultima.Browser.GraphicsWorldView(async (kind, json) =>
        {
            if (_main is { } scene) await scene.ApplyWorldAsync(kind, json);
            else await _module!.InvokeVoidAsync("world", kind, json);
        });
        if (_onMainThread)
        {
            await _module.InvokeVoidAsync("exposeMain", _self = DotNetObjectReference.Create(this));
            var tileSize = await _module.InvokeAsync<int>("groundTileSize");
            var tiles = await _module.InvokeAsync<byte[]>("loadGroundTiles", Navigation.BaseUri);
            _main?.UseGroundTiles(tiles, tileSize);
            _main?.UseEyeImage(await _module.InvokeAsync<byte[]>("loadEyeImage", Navigation.BaseUri));
        }
        else await _module.InvokeVoidAsync("start", _canvas, _self = DotNetObjectReference.Create(this));
        _ = Live.RunAsync(_lifetime.Token);
        // The C# model packages (pines, boulders) reach the scene as descriptors; provisional markers are not drawn.
        Models.Register = async (json, placeholder) =>
        {
            if (placeholder) return;
            if (_main is { } scene) await scene.ApplyWorldAsync("models", json);
            else await _module!.InvokeVoidAsync("world", "models", json);
        };
        _ = Models.LoadAllAsync(_lifetime.Token);
        if (_onMainThread) _ = ReportPoseAsync(_lifetime.Token);
    }

    private Task ReadyAsync(WebGpuRenderer renderer)
    {
        _main?.Attach(renderer);
        _renderer = renderer;
        _ready = true;
        return Task.CompletedTask;
    }

    private ValueTask UpdateFrame(double seconds)
    {
        _main?.Advance(seconds);
        return ValueTask.CompletedTask;
    }

    /// <summary>The player's pose from the rendering worker, for the live session.</summary>
    [JSInvokable]
    public Task Pose(double x, double z, double yaw) => Live.PoseAsync(x, z, yaw);

    // On the main thread the page reads the scene's pose itself, at the worker's rate.
    private async Task ReportPoseAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
        try
        {
            while (await timer.WaitForNextTickAsync(token))
                if (_main?.Pose is [var x, var z, var yaw]) await Live.PoseAsync(x, z, yaw);
        }
        catch (OperationCanceledException) { }
    }

    /// <summary>Test hook for world updates on the main thread (see GraphicsGameScene.ApplyWorldAsync).</summary>
    [JSInvokable]
    public Task World(string kind, string json) => _main?.ApplyWorldAsync(kind, json) ?? Task.CompletedTask;

    /// <summary>Renderer statistics for the page probe (see GraphicsGameScene.StatsJson).</summary>
    [JSInvokable]
    public async Task<string?> Stats() => _renderer is { } renderer && _main is { } scene ? scene.StatsJson(await renderer.StatsAsync()) : null;

    private void Unavailable(WebGpuAvailability availability) => _unavailable = availability.ToString();

    // Main-thread input; the worker host listens on the canvas itself (js/graphics-game.js).
    private void KeyDown(KeyboardEventArgs e) => _main?.Key(e.Code, true);

    private void KeyUp(KeyboardEventArgs e) => _main?.Key(e.Code, false);

    private void PointerMove(PointerEventArgs e)
    {
        if (e.Buttons != 0) _main?.Drag(e.MovementX, e.MovementY);
    }

    private void Wheel(WheelEventArgs e) => _main?.Wheel(e.DeltaY);

    public async ValueTask DisposeAsync()
    {
        _lifetime.Cancel();
        _self?.Dispose();
        if (_module is null) return;
        try
        {
            await _module.InvokeVoidAsync("stop");
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException) { }
    }
}
