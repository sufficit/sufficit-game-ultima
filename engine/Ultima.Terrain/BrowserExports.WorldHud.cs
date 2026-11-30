using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private const int RadarSamples = 25;
    private const double RadarSpacing = 4;

    [JSExport]
    internal static double[] SampleWind(double x, double z, double seconds, double strength)
    {
        var wind = WorldWind.At(x, z, seconds, strength);
        return [wind.East, wind.North, Math.Sqrt(wind.East * wind.East + wind.North * wind.North) / WorldWind.MetresPerSecondPerStrength];
    }

    // The radar raster covers 96 metres, with north at the top and east at the right.
    // Elevation in half metres uses a signed offset to fit into a compact byte sample.
    // Each cell stores elevation followed by the main trail mask.
    [JSExport]
    internal static byte[] SampleRadar(double x, double z)
    {
        var result = new byte[RadarSamples * RadarSamples * 2];
        var half = (RadarSamples - 1) * RadarSpacing / 2;
        for (var row = 0; row < RadarSamples; row++)
        for (var column = 0; column < RadarSamples; column++)
        {
            var east = x + column * RadarSpacing - half;
            var north = z + half - row * RadarSpacing;
            var height = _surface.Height(east, north);
            var offset = (row * RadarSamples + column) * 2;
            result[offset] = (byte)Math.Clamp(Math.Round(height * 2 + 64), 0, 255);
            result[offset + 1] = (byte)(Math.Abs(east - TerrainSurface.PathOffset(north)) < 2 ? 1 : 0);
        }
        return result;
    }
}
