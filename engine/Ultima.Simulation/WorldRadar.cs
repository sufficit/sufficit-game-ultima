namespace Ultima.Terrain;

// The radar's view of one world's ground.
internal static class WorldRadar
{
    private const int Samples = WorldHud.RadarSamples;
    private const double Spacing = 4;

    // RGBA radar tile around a point, see WorldHud.RadarTile.
    internal static byte[] Tile(TerrainSurface surface, double x, double z)
    {
        var tile = new byte[Samples * Samples * 4];
        WorldHud.RadarTile(Sample(surface, x, z), tile);
        return tile;
    }

    // The radar raster covers 96 metres, with north at the top and east at the right.
    // Elevation in half metres uses a signed offset to fit into a compact byte sample.
    // Each cell stores elevation followed by the main trail mask.
    internal static byte[] Sample(TerrainSurface surface, double x, double z)
    {
        var result = new byte[Samples * Samples * 2];
        var half = (Samples - 1) * Spacing / 2;
        for (var row = 0; row < Samples; row++)
        for (var column = 0; column < Samples; column++)
        {
            var east = x + column * Spacing - half;
            var north = z + half - row * Spacing;
            var height = surface.Height(east, north);
            var offset = (row * Samples + column) * 2;
            result[offset] = (byte)Math.Clamp(Math.Round(height * 2 + 64), 0, 255);
            result[offset + 1] = (byte)(Math.Abs(east - TerrainSurface.PathOffset(north)) < 2 ? 1 : 0);
        }
        return result;
    }
}
