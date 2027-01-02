using System.Globalization;
using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine holds the weather and says what each frame draws of it.
    private readonly WorldWeatherNow _weather = new();

    /// <summary>Sets the weather by its engine id (clear, cloudy, fog, rain, heavy-rain), without a blend.</summary>
    internal void SetWeather(string id) => _weather.Choose(id, _lighting);

    // Each frame: rain, wind and fog from the engine's lighting frame; the library wets and dries the ground.
    private void ApplyWeather(double delta)
    {
        var weather = Scene.Weather;
        var drawn = WorldWeatherNow.Drawn(_light, Has(GraphicsFeatures.Fog), Has(GraphicsFeatures.Wind));
        weather.Rain = drawn.Rain;
        weather.FogDensity = drawn.Fog;
        weather.FogColor = new((float)_light[WorldLighting.FogColor], (float)_light[WorldLighting.FogColor + 1], (float)_light[WorldLighting.FogColor + 2]);
        weather.FogHeightFalloff = 1000;
        weather.Wind.Speed = drawn.Wind;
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
        return $"{{\"rain\":{N(_interior?.Cast is null ? weather.Rain : _weather.Rain)},\"wetness\":{N(weather.Wetness)},\"fog\":{N(weather.FogDensity)},\"wind\":{N(weather.Wind.Speed)}}}";
    }
}
