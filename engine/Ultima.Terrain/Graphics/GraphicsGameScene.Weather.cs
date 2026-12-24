using System.Globalization;
using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Babylon.js fogs with exp(-(d·ρ)²) and this renderer with exp(-σ·d); σ = ρ gives the same visibility at the
    // distance where both leave 37% (140 m in clear weather) and a little more haze closer.
    private const double FogSpan = 64;

    // The engine's wind level is unitless (0.06 clear, 0.24 in heavy rain); this maps it to metres per second.
    private const double WindSpeed = 25;
    private string _weatherMode = "clear";
    private float _castRain;

    /// <summary>Sets the weather by its engine id (clear, cloudy, fog, rain, heavy-rain), without a blend.</summary>
    internal void SetWeather(string id)
    {
        var profile = WorldWeather.Find(id.Trim().Trim('"'));
        _weatherMode = profile.Id;
        _castRain = (float)Math.Clamp(profile.Rain, 0, 1);
        _lighting.SetWeather(profile, immediate: true);
        _lighting.ResetSky();
    }

    // Each frame: rain, wind and fog from the engine's lighting frame; the library wets and dries the ground.
    private void ApplyWeather(double delta)
    {
        var weather = Scene.Weather;
        weather.Rain = (float)Math.Clamp(_light[WorldLighting.Rain], 0, 1);
        weather.FogDensity = Has(GraphicsFeatures.Fog) ? (float)(_light[WorldLighting.Fog] / FogSpan) : 0;
        weather.FogColor = new((float)_light[WorldLighting.FogColor], (float)_light[WorldLighting.FogColor + 1], (float)_light[WorldLighting.FogColor + 2]);
        weather.FogHeightFalloff = 1000;
        weather.Wind.Speed = Has(GraphicsFeatures.Wind) ? (float)(_light[WorldLighting.Wind] * WindSpeed) : 0;
        var direction = ToGraphics(_light[WorldLighting.RainDirectionLow], 0, _light[WorldLighting.RainDirectionLow + 2]);
        if (direction.LengthSquared() > 1e-6f) weather.Wind.Direction = Vector3.Normalize(direction);
        weather.Advance(delta);
        ApplyGrassWind();
    }

    // {rain, wetness, fog, wind} for the measurement probe.
    private string WeatherJson()
    {
        static string N(double value) => value.ToString("0.#####", CultureInfo.InvariantCulture);
        var weather = Scene.Weather;
        return $"{{\"rain\":{N(_interior?.Cast is null ? weather.Rain : _castRain)},\"wetness\":{N(weather.Wetness)},\"fog\":{N(weather.FogDensity)},\"wind\":{N(weather.Wind.Speed)}}}";
    }
}
