using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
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
    internal static byte[] SampleRadarTile(double x, double z) =>
        WorldRadar.Tile(_world.Ground.Surface, x, z);

    // Readings of the world HUD, see WorldHud.Readings. Absent sun or wind values are NaN.
    [JSExport]
    internal static double[] HudReadings(double sunX, double sunY, double sunZ, double windEast, double windNorth,
        double windStrength, double roomSpan)
    {
        var result = new double[WorldHud.ReadingsSize];
        WorldHud.Readings(sunX, sunY, sunZ, windEast, windNorth, windStrength, roomSpan, result);
        return result;
    }
}
