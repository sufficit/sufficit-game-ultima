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

    private readonly CancellationTokenSource _lifetime = new();

    protected override void OnInitialized()
    {
        var query = new Uri(Navigation.Uri).Query;
        _onMainThread = query.Contains("render=main", StringComparison.Ordinal);
        if (!_onMainThread) return;
        _options = GraphicsGameScene.OptionsFor(query.Contains("gpuTiming=1", StringComparison.Ordinal));
        _main = new GraphicsGameScene { AssetBase = Navigation.BaseUri };
        _scene = _main.Scene;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender) return;
        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
        // The live session draws the shared world here: on the main thread directly, otherwise through the worker.
        Live.View = new Ultima.Browser.GraphicsWorldView(json =>
        {
            if (_main is { } scene) { scene.ApplyEdits(json); return ValueTask.CompletedTask; }
            return _module!.InvokeVoidAsync("edits", json);
        }, async json =>
        {
            if (_main is { } scene) await scene.SetPlacementsAsync(json);
            else await _module!.InvokeVoidAsync("placements", json);
        });
        if (_onMainThread)
        {
            await _module.InvokeVoidAsync("exposeMain", _self = DotNetObjectReference.Create(this));
            var tileSize = await _module.InvokeAsync<int>("groundTileSize");
            var tiles = await _module.InvokeAsync<byte[]>("loadGroundTiles", Navigation.BaseUri);
            _main?.UseGroundTiles(tiles, tileSize);
        }
        else await _module.InvokeVoidAsync("start", _canvas);
        _ = Live.RunAsync(_lifetime.Token);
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
