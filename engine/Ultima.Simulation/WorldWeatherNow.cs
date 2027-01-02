namespace Ultima.Terrain;

/// <summary>
/// The weather chosen for the world and what a view draws of it each frame. It uses no renderer type.
/// </summary>
internal sealed class WorldWeatherNow
{
    private WorldWeather.Profile _profile = WorldWeather.Find("clear");

    /// <summary>The engine id of the weather (clear, cloudy, fog, rain, heavy-rain).</summary>
    internal string Mode => _profile.Id;

    /// <summary>The unitless wind level of the weather.</summary>
    internal double Wind => _profile.Wind;

    /// <summary>How hard the chosen weather rains, from 0 to 1, before any blend.</summary>
    internal float Rain => WorldWeatherAir.Rain(_profile.Rain);

    /// <summary>Changes the weather without a blend; an unknown id means clear weather. The id may come quoted.</summary>
    internal void Choose(string id, WorldLighting lighting)
    {
        _profile = WorldWeather.Find(id.Trim().Trim('"'));
        lighting.SetWeather(_profile, immediate: true);
        lighting.ResetSky();
    }

    /// <summary>The rain that reaches a character: none under a roof.</summary>
    internal float RainOn(bool sheltered) => sheltered ? 0 : Rain;

    /// <summary>The rain, fog and wind to draw from a lighting frame; fog and wind can be turned off.</summary>
    internal static (float Rain, float Fog, float Wind) Drawn(ReadOnlySpan<double> light, bool fog, bool wind) =>
        (WorldWeatherAir.Rain(light[WorldLighting.Rain]),
            fog ? (float)WorldWeatherAir.FogDensity(light[WorldLighting.Fog]) : 0,
            wind ? WorldWeatherAir.WindSpeed(light[WorldLighting.Wind]) : 0);
}
