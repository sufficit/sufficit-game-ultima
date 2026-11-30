using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] LanternSettingsResult = new double[WorldLanterns.SettingsSize];

    /// <summary>
    /// Lantern settings clamped to the model's ranges (pass NaN for absent parameters): pole height, light colour,
    /// intensity, lumens (NaN when unset), activation distance, enabled.
    /// </summary>
    [JSExport]
    internal static double[] LanternSettings(double poleHeight, double rgb, double intensity, double lumens,
        double activation, double enabled)
    {
        WorldLanterns.Settings(poleHeight, rgb, intensity, lumens, activation, enabled, LanternSettingsResult);
        return LanternSettingsResult;
    }

    /// <summary>Light intensity for a lantern's lumens (NaN when unset) or intensity parameter.</summary>
    [JSExport]
    internal static double LanternIntensity(double lumens, double intensity) => WorldLanterns.Intensity(lumens, intensity);

    /// <summary>Whether a lantern shines, given (x, z) pairs of avatar positions.</summary>
    [JSExport]
    internal static bool LanternActive(double enabled, double lumens, double intensity, double activation, double x,
        double z, double[] avatars) => WorldLanterns.Active(enabled, lumens, intensity, activation, x, z, avatars);

    /// <summary>Index of the lantern within reach of (x, y, z), from (x, y, z, order) entries, or -1.</summary>
    [JSExport]
    internal static int NearestLantern(double x, double y, double z, double[] lanterns) =>
        WorldLanterns.Nearest(x, y, z, lanterns);
}
