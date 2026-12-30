namespace Ultima.Terrain;

/// <summary>
/// Maps the unitless intensities of the lighting frame (WorldLighting), calibrated for Babylon.js, onto a physically
/// based renderer. Fitted with the light-parity scenario: the grass left of the path measures 0.267 at a summer noon
/// and 0.095 at night against 0.263 and 0.095 in Babylon.js. With an environment map the renderer takes its ambient
/// light from it, so the hemisphere scale has no visible effect. The gamma exponent stayed at 1 because the same
/// linear scales fit day and night.
/// </summary>
internal readonly record struct WorldLightScale(double Sun, double Hemisphere, double Environment, double Gamma)
{
    /// <summary>The calibrated scales.</summary>
    internal static readonly WorldLightScale Fitted = new(1.65, .55, .25, 1);

    /// <summary>Strength of the standard glow around bright surfaces.</summary>
    internal const float Bloom = .05f;

    /// <summary>Strength of the glow, with the player's bloom setting in percent.</summary>
    internal static float BloomOf(int percent) => Bloom * percent / 100;

    /// <summary>Intensity of the sun for a lighting frame.</summary>
    internal float SunOf(ReadOnlySpan<double> light) => (float)(Math.Pow(light[WorldLighting.SunIntensity], Gamma) * Sun);

    /// <summary>Intensity of the sky's hemisphere light, with the player's ambient light setting in percent.</summary>
    internal float HemisphereOf(ReadOnlySpan<double> light, int ambientPercent) =>
        (float)(Math.Pow(light[WorldLighting.Hemisphere], Gamma) * Hemisphere * ambientPercent / 100);

    /// <summary>Intensity of the environment map, with the player's ambient light setting in percent.</summary>
    internal float EnvironmentOf(ReadOnlySpan<double> light, int ambientPercent) =>
        (float)(Math.Pow(light[WorldLighting.Environment], Gamma) * Environment * ambientPercent / 100);
}
