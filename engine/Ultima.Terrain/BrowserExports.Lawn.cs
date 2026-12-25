using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // Prepares the authored lawn strip (TerrainLawnTemplate) from the GLB vertices; returns its id for BuildLawnTile.
    [JSExport]
    internal static int RegisterLawnTemplate(double[] positions, double[] uvs, int[] indices)
    {
        _world.LawnTemplates.Add(TerrainLawnTemplate.From(positions, uvs, indices));
        return _world.LawnTemplates.Count - 1;
    }

    // A lawn tile from samples [x, y, z, height, yaw, shade] per strip, rooted on the drawn ground (see TerrainLawn.Build).
    [JSExport]
    internal static byte[] BuildLawnTile(int template, double[] samples) =>
        TerrainLawn.Build(_world.LawnTemplates[template], samples, (x, z) => VisibleGroundHeight(x, z, true, double.NaN));
}
