using System.Numerics;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using Sufficit.Graphics.WebGpu;

namespace Ultima.Pages;

public partial class GraphicsPreview
{
    private ElementReference _lightIndicator;
    private Task<IJSInProcessObjectReference>? _lightModule;
    private IJSInProcessObjectReference? _lightDisplay;
    private WebGpuRenderer? _previewRenderer;
    private (int X, int Y, bool Front)? _lastLightPosition;

    private async Task PrepareLightIndicatorAsync(WebGpuRenderer renderer)
    {
        var cancellation = _lifetime.Token;
        _lightModule ??= JS.InvokeAsync<IJSInProcessObjectReference>("import", "./js/graphics-preview-light.mjs").AsTask();
        var display = await _lightModule;
        if (cancellation.IsCancellationRequested) return;
        _lightDisplay = display;
        _previewRenderer = renderer;
    }

    private ValueTask UpdateLightIndicator(double _)
    {
        if (_previewRenderer is not { Scene: not null } renderer || _lightDisplay is not { } display)
            return ValueTask.CompletedTask;

        // SunDirection is the travel direction. Reverse it to point toward the source.
        // The right-handed view has +Z toward the camera, while CSS has +Y down.
        var source = -Vector3.Normalize(renderer.Lighting.SunDirection);
        var view = Vector3.TransformNormal(source, renderer.Camera.View);
        var position = (X: (int)MathF.Round(view.X * 100), Y: (int)MathF.Round(-view.Y * 100), Front: view.Z >= 0);
        if (_lastLightPosition != position)
        {
            _lastLightPosition = position;
            display.InvokeVoid("update", _lightIndicator, position.X, position.Y, position.Front);
        }

        return ValueTask.CompletedTask;
    }

    private async ValueTask DisposeLightIndicatorAsync()
    {
        _previewRenderer = null;
        _lightDisplay = null;
        if (_lightModule is null) return;
        try { await (await _lightModule).DisposeAsync(); }
        catch (JSException) { }
    }
}
