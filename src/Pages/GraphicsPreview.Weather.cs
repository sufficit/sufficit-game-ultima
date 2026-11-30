using System.Numerics;
using Microsoft.JSInterop;
using Sufficit.Graphics;
using Sufficit.Graphics.Effects;

namespace Ultima.Pages;

public partial class GraphicsPreview
{
    private bool _wind, _water, _rain;
    private WaterSurface? _previewWater;
    private float _previewScale;
    private PreviewCanopy? _canopy;
    private static bool HasWindResponse(string? id) =>
        id is "flora.pine" or "flora.fern" or "flora.flowers" or "scenery.bush" or "scenery.grass2";

    private void PrepareWeatherScene(Scene scene, string id)
    {
        var bounds = scene.ComputeBounds();
        _previewWater = null;
        if (!bounds.IsEmpty)
        {
            _previewScale = Math.Max(.25f, bounds.Size.Length());
            _previewWater = new WaterSurface
            {
                Name = "Preview water",
                Center = new(bounds.Center.X, bounds.Min.Y + _previewScale * .025f, bounds.Center.Z),
                Size = new(Math.Max(bounds.Size.X, bounds.Size.Z) * 2.5f),
                Resolution = 32
            };
            // The renderer allocates the water grid during scene upload. The frame callback can
            // then remove or restore the same surface without reloading the asset or reframing.
            scene.Water.Add(_previewWater);
        }

        if (HasWindResponse(id))
        {
            foreach (var material in scene.Materials)
                material.WindResponse = material.DoubleSided ? .8f : .3f;
        }

        ConfigureWeather(scene);
        _scene = scene;
    }

    private void ConfigureWeather(Scene scene)
    {
        scene.Weather.Wind.Speed = _wind ? 6 : 0;
        scene.Weather.Rain = _rain ? .65f : 0;
        if (_previewWater is not { } water) return;
        // Scale the local pond waves to the chosen model; wavelength and amplitude are in metres.
        var amplitude = _previewScale * (_wind ? .012f : .003f);
        water.Waves.Clear();
        water.Waves.Add(new(Vector2.UnitX, _previewScale * .42f, amplitude, .25f));
        water.Waves.Add(new(Vector2.Normalize(new(.55f, .83f)), _previewScale * .24f, amplitude * .45f, .15f));
    }

    private ValueTask UpdatePreviewFrame(double seconds)
    {
        if (_scene is { } scene && ReferenceEquals(scene, _previewRenderer?.Scene))
        {
            _canopy?.Advance(scene, _wind, _rain, seconds);
            if (_previewWater is { } water)
            {
                if (_water && scene.Water.Count == 0) scene.Water.Add(water);
                if (!_water && scene.Water.Count != 0) scene.Water.Remove(water);
            }
        }
        return UpdateLightIndicator(seconds);
    }

    private Task SetWindAsync(bool enabled) { _wind = enabled; return ApplyPreviewWeatherAsync(); }
    private Task SetWaterAsync(bool enabled) { _water = enabled; return ApplyPreviewWeatherAsync(); }
    private Task SetRainAsync(bool enabled) { _rain = enabled; return ApplyPreviewWeatherAsync(); }

    private async Task ApplyPreviewWeatherAsync()
    {
        if (_scene is { } scene) ConfigureWeather(scene);
        if (_webGlModule?.IsCompletedSuccessfully == true)
            await _webGlModule.Result.InvokeVoidAsync("setEffects", _canvas, _wind, _water, _rain);
    }
}
