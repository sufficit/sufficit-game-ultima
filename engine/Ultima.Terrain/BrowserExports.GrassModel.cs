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

    // Streams the finished tile to Babylon in one interop call. A negative template selects procedural ribbons.
    [JSExport]
    internal static byte[] BuildGardenGrassGeometry(int tileX, int tileZ, int subdivisions, double worldHalf,
        int tileSize, string tier, int template, bool onVisibleGround)
    {
        var samples = BuildGrassTile(tileX, tileZ, subdivisions, worldHalf, tileSize);
        if (samples.Length == 0) return [];
        return template >= 0 ? BuildLawnTile(template, samples) : BuildGrassClumps(samples, tier, onVisibleGround);
    }
}
