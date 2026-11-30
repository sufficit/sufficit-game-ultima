using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static double[] SampleCanopyWind(double[] positions, double seconds, double strength) =>
        WorldWind.SampleCanopy(positions, seconds, strength);

    [JSExport]
    internal static double[] SampleWindRadar(double x, double z, double seconds, double strength) =>
        WorldWind.SampleRadar(x, z, seconds, strength);
}
