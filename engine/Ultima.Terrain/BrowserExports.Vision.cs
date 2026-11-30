using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // Detailed grass, simplified grass and detailed scenery weather, in world metres.
    [JSExport]
    internal static double[] VisionDetailRanges(string species, bool economical)
        => WorldVision.DetailRanges(species, economical);
}
