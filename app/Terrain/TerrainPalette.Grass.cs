namespace Ultima.Terrain;

internal sealed partial class TerrainPalette
{
    internal const int GrassTileSize = 8;

    // Each clump is [world X, root Y, world Z, height, yaw, shade].
    // The absolute cell hash makes placement repeatable when a tile is streamed back in.
    internal double[] BuildGrassTile(int tileX, int tileZ, int subdivisions, double worldHalf, int tileSize = GrassTileSize)
    {
        var divisions = Math.Clamp(subdivisions, 1, 24);
        var step = (double)tileSize / divisions;
        var paints = PaintsTouchingChunk((double)tileX * tileSize, (double)tileZ * tileSize, tileSize, 0);
        var result = new List<double>(divisions * divisions * 6);
        for (var j = 0; j < divisions; j++)
        for (var i = 0; i < divisions; i++)
        {
            var cellX = tileX * divisions + i;
            var cellZ = tileZ * divisions + j;
            var x = (cellX + .12 + GrassRandom(cellX, cellZ, 1) * .76) * step;
            var z = (cellZ + .12 + GrassRandom(cellX, cellZ, 2) * .76) * step;
            if (Math.Abs(x) > worldHalf || Math.Abs(z) > worldHalf) continue;

            var depth = surface.Depth(x, z);
            var y = surface.Height(x, z, depth);
            var coverage = Color(x, y, z, TerrainSurface.PathOffset(z), depth, paints).Grass;
            if (GrassRandom(cellX, cellZ, 3) >= coverage * .96) continue;

            result.Add(x);
            result.Add(y - .035);
            result.Add(z);
            result.Add((.17 + .29 * GrassRandom(cellX, cellZ, 4)) * (.65 + .35 * coverage));
            result.Add(Math.Tau * GrassRandom(cellX, cellZ, 5));
            result.Add(.7 + .3 * GrassRandom(cellX, cellZ, 6));
        }
        return result.ToArray();
    }

    private static double GrassRandom(int x, int z, int salt)
    {
        var bits = unchecked((uint)x * 9636599u ^ (uint)z * 6444937u ^ (uint)salt * 279470273u);
        bits = unchecked((bits ^ (bits >> 16)) * 0x7feb352du);
        bits = unchecked((bits ^ (bits >> 15)) * 0x846ca68bu);
        return (bits ^ (bits >> 16)) / 4294967296.0;
    }
}
