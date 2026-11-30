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
}
