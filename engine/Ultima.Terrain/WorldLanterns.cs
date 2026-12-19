using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>
/// Garden lantern rules: placement settings within the ranges the server's <see cref="LanternPlacementModel"/>
/// declares, the light output for lumens, the proximity sensor and which lantern the player can switch.
/// </summary>
internal static class WorldLanterns
{
    /// <summary>Horizontal reach, in metres, within which the player can switch a lantern.</summary>
    internal const double Reach = 2;
    /// <summary>Largest height difference, in metres, between the player and a switchable lantern.</summary>
    internal const double ReachHeight = 2;
    /// <summary>Highest light output the renderer uses (5000 lm).</summary>
    internal const double MaximumIntensity = 3;

    // Settings layout: pole height, light colour, intensity, lumens (NaN when unset), activation distance, enabled.
    internal const int SettingsSize = 6;

    /// <summary>
    /// Clamps the stored parameters (NaN when absent) to the model's ranges, with the model's defaults. Lumens stay NaN
    /// when unset: the intensity parameter then sets the output.
    /// </summary>
    internal static void Settings(double poleHeight, double rgb, double intensity, double lumens, double activation,
        double enabled, Span<double> output)
    {
        output[0] = Read(LanternPlacementModel.PoleHeight, poleHeight);
        output[1] = Read(LanternPlacementModel.LightColor, rgb);
        output[2] = Read(LanternPlacementModel.LightIntensity, intensity);
        output[3] = double.IsFinite(lumens) ? Math.Clamp(lumens, LanternPlacementModel.LightLumens.Min, LanternPlacementModel.LightLumens.Max) : double.NaN;
        output[4] = Read(LanternPlacementModel.ActivationDistance, activation);
        output[5] = Read(LanternPlacementModel.LightEnabled, enabled);
    }

    /// <summary>
    /// Light intensity for a lantern. Up to the nominal lamp output it scales linearly, as the original garden exposure;
    /// above it a logarithmic curve keeps steps perceptible up to 5000 lm without clipping.
    /// </summary>
    internal static double Intensity(double lumens, double intensity)
    {
        if (!double.IsFinite(lumens)) return intensity;
        var nominal = LanternPlacementModel.LightIntensity.Default;
        var nominalLumens = nominal * 4 * Math.PI;
        if (lumens <= nominalLumens) return lumens * nominal / nominalLumens;
        var fraction = Math.Log(lumens / nominalLumens) / Math.Log(LanternPlacementModel.LightLumens.Max / nominalLumens);
        return nominal + (MaximumIntensity - nominal) * fraction;
    }

    /// <summary>Height above the ground of the lantern light the day figure was derived for (a 3 m pole).</summary>
    internal const double DayLightHeight = 3.17;

    /// <summary>
    /// Candela scale of a lantern light at a daylight level (0 at night, 1 by day): the night figure, the day one times
    /// the square of its height ratio when the light hangs lower than <see cref="DayLightHeight"/>, or between, with the
    /// level kept to its range.
    /// </summary>
    internal static double Scale(double night, double day, double daylight, double height)
    {
        var ratio = Math.Min(1, Math.Max(0, height) / DayLightHeight);
        return night + (day * ratio * ratio - night) * Math.Clamp(daylight, 0, 1);
    }

    /// <summary>
    /// Whether a lantern shines: enabled, with some output, and either without a sensor or with an avatar within the
    /// activation distance on the horizontal plane. <paramref name="avatars"/> holds (x, z) pairs.
    /// </summary>
    internal static bool Active(double enabled, double lumens, double intensity, double activation, double x, double z,
        ReadOnlySpan<double> avatars)
    {
        if (enabled != 1 || Intensity(lumens, intensity) <= 0) return false;
        if (activation == 0) return true;
        for (var i = 0; i + 1 < avatars.Length; i += 2)
        {
            double dx = avatars[i] - x, dz = avatars[i + 1] - z;
            if (dx * dx + dz * dz <= activation * activation) return true;
        }
        return false;
    }

    /// <summary>
    /// Index of the lantern the player at (x, y, z) can switch, or -1. <paramref name="lanterns"/> holds (x, y, z, order)
    /// per lantern; on equal distance the lowest order wins.
    /// </summary>
    internal static int Nearest(double x, double y, double z, ReadOnlySpan<double> lanterns)
    {
        var best = -1;
        double nearest = Reach * Reach, order = 0;
        for (var i = 0; i + 3 < lanterns.Length; i += 4)
        {
            if (Math.Abs(lanterns[i + 1] - y) > ReachHeight) continue;
            double dx = lanterns[i] - x, dz = lanterns[i + 2] - z;
            var distance = dx * dx + dz * dz;
            if (distance > nearest || (distance == nearest && best >= 0 && lanterns[i + 3] >= order)) continue;
            (best, nearest, order) = (i / 4, distance, lanterns[i + 3]);
        }
        return best;
    }

    private static double Read(PlacementParameter parameter, double value) =>
        double.IsFinite(value) ? Math.Clamp(value, parameter.Min, parameter.Max) : parameter.Default;
}
