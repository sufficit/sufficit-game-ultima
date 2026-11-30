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
    private bool _ready;
    private string? _unavailable;

    [Inject] private NavigationManager Navigation { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    protected override void OnInitialized()
    {
        _onMainThread = new Uri(Navigation.Uri).Query.Contains("render=main", StringComparison.Ordinal);
        if (!_onMainThread) return;
        _main = new GraphicsGameScene();
        _scene = _main.Scene;
    }

    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!firstRender || _onMainThread) return;
        _module = await JS.InvokeAsync<IJSObjectReference>("import", "./js/graphics-game.js");
        await _module.InvokeVoidAsync("start", _canvas);
    }

    private Task ReadyAsync(WebGpuRenderer renderer)
    {
        _main?.Attach(renderer);
        _ready = true;
        return Task.CompletedTask;
    }

    private ValueTask UpdateFrame(double seconds)
    {
        _main?.Advance(seconds);
        return ValueTask.CompletedTask;
    }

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
        if (_module is null) return;
        try
        {
            await _module.InvokeVoidAsync("stop");
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException) { }
    }
}
