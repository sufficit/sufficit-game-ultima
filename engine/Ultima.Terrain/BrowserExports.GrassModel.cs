using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // Grass ribbons for a tile (TerrainGrassModel): samples are [x, y, z, height, yaw, shade] per clump, tier is "far",
    // "compact" or "full"; with onVisibleGround the roots follow the drawn ground (the exterior of tunnel chunks).
    [JSExport]
    internal static byte[] BuildGrassClumps(double[] samples, string tier, bool onVisibleGround) =>
        TerrainGrassModel.Build(samples, TerrainGrassModel.ParseTier(tier),
            onVisibleGround ? (x, z) => VisibleGroundHeight(x, z, true, double.NaN) : null);
}
