using Ultima.Terrain;

internal static class GrassTileChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var palette = new TerrainPalette(surface);
        var left = palette.BuildGrassTile(1, 0, 17, 100);
        var right = palette.BuildGrassTile(2, 0, 17, 100);
        check("Grass uses repeatable, nonoverlapping world tile coordinates",
            left.Length > 0 && right.Length > 0 && left.SequenceEqual(palette.BuildGrassTile(1, 0, 17, 100)) &&
            left.Chunk(6).All(c => c[0] is >= 8 and < 16 && c[2] is >= 0 and < 8 && c[1] == -.035) &&
            right.Chunk(6).All(c => c[0] is >= 16 and < 24));
        check("Grass placement respects world bounds",
            palette.BuildGrassTile(2, 0, 17, 15).Length == 0);

        palette.SetPaints([12, 4, 10000, 5]);
        check("Water suppresses vegetation even on otherwise grassy tiles",
            palette.BuildGrassTile(1, 0, 17, 100).Length == 0);
    }
}
