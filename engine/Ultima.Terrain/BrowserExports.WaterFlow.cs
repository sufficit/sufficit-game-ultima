using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static double[] WaterCurrent(double x, double z, double radius)
    {
        var (east, north) = WorldWaterFlow.At(_ground.Surface, x, z, radius);
        return [east, north];
    }
}
