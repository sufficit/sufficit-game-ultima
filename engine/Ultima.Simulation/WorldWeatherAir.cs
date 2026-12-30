namespace Ultima.Terrain;

/// <summary>
/// The weather levels of the lighting frame in the measures a view draws with. It uses no renderer type.
/// </summary>
internal static class WorldWeatherAir
{
    // Babylon.js fogs with exp(-(d·ρ)²) and Sufficit.Graphics with exp(-σ·d); σ = ρ gives the same visibility at the
    // distance where both leave 37% (140 m in clear weather) and a little more haze closer.
    private const double FogSpan = 64;

    // The wind level is unitless (0.06 clear, 0.24 in heavy rain); this maps it to metres per second.
    private const double WindScale = 25;

    /// <summary>How hard it rains, from 0 (dry) to 1; heavy rain has a higher level and stays at 1.</summary>
    internal static float Rain(double level) => (float)Math.Clamp(level, 0, 1);

    /// <summary>The fog density per metre.</summary>
    internal static double FogDensity(double level) => level / FogSpan;

    /// <summary>The wind speed, in metres per second.</summary>
    internal static float WindSpeed(double level) => (float)(level * WindScale);
}
