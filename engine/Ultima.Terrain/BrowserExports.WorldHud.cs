using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private const int RadarSamples = WorldHud.RadarSamples;
    private const double RadarSpacing = 4;

    [JSExport]
    internal static double[] SampleWind(double x, double z, double seconds, double strength)
    {
        var wind = WorldWind.At(x, z, seconds, strength);
        return [wind.East, wind.North, Math.Sqrt(wind.East * wind.East + wind.North * wind.North) / WorldWind.MetresPerSecondPerStrength];
    }

    // [tick interval ms, marker range m] of the HUD sampling, see WorldHud.
    [JSExport]
    internal static double[] HudSampling() => [WorldHud.TickMs, WorldHud.MarkerRange];

    // [centre x, centre z, next refresh ms] when a new radar tile is due, otherwise NaN; see WorldHud.RadarRefresh.
    [JSExport]
    internal static double[] RadarRefresh(double x, double z, double lastX, double lastZ, double nowMs, double nextMs) =>
        WorldHud.RadarRefresh(x, z, lastX, lastZ, nowMs, nextMs, out var centreX, out var centreZ)
            ? [centreX, centreZ, nowMs + WorldHud.RadarRefreshMs]
            : [double.NaN, double.NaN, nextMs];

    // RGBA radar tile, see WorldHud.RadarTile.
    [JSExport]
    internal static byte[] SampleRadarTile(double x, double z)
    {
        var tile = new byte[RadarSamples * RadarSamples * 4];
        WorldHud.RadarTile(SampleRadar(x, z), tile);
        return tile;
    }

    // Readings of the world HUD, see WorldHud.Readings. Absent sun or wind values are NaN.
    [JSExport]
    internal static double[] HudReadings(double sunX, double sunY, double sunZ, double windEast, double windNorth,
        double windStrength, double roomSpan)
    {
        var result = new double[WorldHud.ReadingsSize];
        WorldHud.Readings(sunX, sunY, sunZ, windEast, windNorth, windStrength, roomSpan, result);
        return result;
    }

    // The radar raster covers 96 metres, with north at the top and east at the right.
    // Elevation in half metres uses a signed offset to fit into a compact byte sample.
    // Each cell stores elevation followed by the main trail mask.
    internal static byte[] SampleRadar(double x, double z)
    {
        var result = new byte[RadarSamples * RadarSamples * 2];
        var half = (RadarSamples - 1) * RadarSpacing / 2;
        for (var row = 0; row < RadarSamples; row++)
        for (var column = 0; column < RadarSamples; column++)
        {
            var east = x + column * RadarSpacing - half;
            var north = z + half - row * RadarSpacing;
            var height = _world.Ground.Surface.Height(east, north);
            var offset = (row * RadarSamples + column) * 2;
            result[offset] = (byte)Math.Clamp(Math.Round(height * 2 + 64), 0, 255);
            result[offset + 1] = (byte)(Math.Abs(east - TerrainSurface.PathOffset(north)) < 2 ? 1 : 0);
        }
        return result;
    }
}
