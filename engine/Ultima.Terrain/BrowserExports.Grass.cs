using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    [JSExport]
    internal static double[] BuildGrassTile(int tileX, int tileZ, int subdivisions, double worldHalf, int tileSize)
        => _palette.BuildGrassTile(tileX, tileZ, subdivisions, worldHalf, tileSize);
}
