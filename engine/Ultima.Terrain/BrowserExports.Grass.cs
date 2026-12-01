using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static GrassFootprints _grassFootprints = new();

    [JSExport]
    internal static byte[] UpdateGrassFootprints(int x, int z, double elapsed, double wetness, double[] feet)
        => _grassFootprints.Update(x, z, elapsed, wetness, feet, Height);

    [JSExport]
    internal static double DirtCoverage(double x, double y, double z) => _palette.DirtCoverage(x, y, z);

    [JSExport]
    internal static double[] AdvanceDirtTrackWeather(double moisture, double rain, double seconds)
    {
        var weather = TerrainDirtTracks.AdvanceWeather(moisture, rain, seconds);
        return [weather.Moisture, weather.FadePerSecond];
    }

    [JSExport]
    internal static double[] BuildGrassTile(int tileX, int tileZ, int subdivisions, double worldHalf, int tileSize)
        => _palette.BuildGrassTile(tileX, tileZ, subdivisions, worldHalf, tileSize);

    // Near/horizon distances in metres, samples per tile edge, lawn range and samples, compact ribbon flag.
    [JSExport]
    internal static double[] GrassQuality(string species, string density, bool constrained, string graphicsStyle,
        int densityLevel, int nearPercent, int horizonPercent)
    {
        var detail = WorldTerrainQuality.Grass(species, density, constrained, graphicsStyle, densityLevel, nearPercent, horizonPercent);
        return [detail.NearRange, detail.Horizon, detail.NearDivisions, detail.FarDivisions,
            detail.LawnRange, detail.LawnDivisions, detail.Compact ? 1 : 0];
    }
}
