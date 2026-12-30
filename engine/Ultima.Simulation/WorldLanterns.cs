using System.Text.Json;
using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>
/// Garden lantern rules: placement settings within the ranges the server's <see cref="LanternPlacementModel"/>
/// declares, the light output for lumens, the proximity sensor and which lantern the player can switch.
/// </summary>
internal static class WorldLanterns
{
    /// <summary>Horizontal reach, in metres, within which the player can switch a lantern.</summary>
    internal static double Reach => WorldRules.Current.LanternReach;
    /// <summary>Largest height difference, in metres, between the player and a switchable lantern.</summary>
    internal static double ReachHeight => WorldRules.Current.LanternReachHeight;
    /// <summary>Highest light output the renderer uses (5000 lm).</summary>
    internal const double MaximumIntensity = 3;

    // Settings layout: pole height, light colour, intensity, lumens (NaN when unset), activation distance, enabled.
    internal const int SettingsSize = 6;

    /// <summary>Reads a lantern's settings from the server's placement.</summary>
    internal static void Settings(JsonElement placement, Span<double> output)
    {
        var parameters = placement.TryGetProperty("parameters", out var values) ? values : default;
        double Parameter(string name) =>
            parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
        Settings(Parameter("poleHeight"), Parameter("lightRgb"), Parameter("lightIntensity"), Parameter("lightLumens"),
            Parameter("activationDistance"), Parameter("lightEnabled"), output);
    }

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

    /// <summary>Height above the ground of the lantern light the candela figures were derived for (a 3 m pole).</summary>
    internal const double ReferenceHeight = 3.17;

    /// <summary>
    /// Candela scale of a lantern light at a daylight level (0 at night, 1 by day) and at a light height: the night and
    /// day figures blended by the level, times the square of the height ratio when the light hangs lower than
    /// <see cref="ReferenceHeight"/>, so that every post gives the same light at its foot. The light falls with the
    /// square of the distance, so a shorter post would otherwise burn the ground under it.
    /// </summary>
    internal static double Scale(double night, double day, double daylight, double height)
    {
        var ratio = Math.Min(1, Math.Max(0, height) / ReferenceHeight);
        return (night + (day - night) * Math.Clamp(daylight, 0, 1)) * ratio * ratio;
    }

    /// <summary>
    /// Candela per unit of intensity of the garden scene's lantern lights (<c>GraphicsGameScene.Lanterns.cs</c>). The
    /// renderer falls with the square of the distance inside the range window, so the figure is set by the peak of the
    /// pool, not by the mean of the frame: at 10 the strongest lantern the model allows lights the foot of any post to
    /// 3 units of irradiance (<see cref="FootIrradiance"/>), 0.43 on ground of albedo 0.45, under the 0.76 from which
    /// the renderer's tone mapper starts turning a colour towards white.
    /// </summary>
    internal const double SceneCandela = 10;

    /// <summary>
    /// Irradiance the garden scene's lantern light gives the ground at the foot of its post, on ground facing the
    /// light: its candela at night after <see cref="Scale"/>, over the square of its height in metres.
    /// </summary>
    internal static double FootIrradiance(double intensity, double height) =>
        intensity * SceneCandela * Scale(1, 1, 0, height) / Math.Max(height * height, 1e-6);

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
