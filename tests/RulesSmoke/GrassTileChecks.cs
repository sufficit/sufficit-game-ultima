using Ultima.Terrain;

internal static class GrassTileChecks
{
    internal static void Run(Action<string, bool> check)
    {
        GrassFootprintChecks.Run(check);
        GraphicsGrassRootChecks.Run(check);
        var human = WorldVision.DetailRanges("homo-sapiens", false);
        var elf = WorldVision.DetailRanges("elf", false);
        check("Elf vision extends all scenery detail bands", elf.Zip(human).All(pair => pair.First > pair.Second));
        check("Economy reduces grass detail and horizon ranges",
            WorldVision.DetailRanges("homo-sapiens", true).Take(2).Zip(human).All(pair => pair.First < pair.Second));
        foreach (var density in new[] { "normal", "dense", "very-dense" })
        {
            var standard = WorldTerrainQuality.Grass("homo-sapiens", density, false, "padrao");
            var selective = WorldTerrainQuality.Grass("homo-sapiens", density, false, "terreno");
            var nearRange = selective.NearRange;
            selective.NearRange = standard.NearRange;
            check($"Selective terrain changes only the grass crossfade range for {density}",
                nearRange == 20 && standard.NearRange == 30 && selective == standard);
        }
        check("Selective terrain preserves the species vision multiplier",
            Math.Abs(WorldTerrainQuality.Grass("elf", "dense", false, "terreno").NearRange - 28) < .0001);
        check("Constrained renderers continue to use compact grass",
            WorldTerrainQuality.Grass("homo-sapiens", "dense", true, "terreno") == (20, 52, 17, 12, 5.5, 5, true));
        var sparse = WorldTerrainQuality.Grass("homo-sapiens", "dense", false, "padrao", 0, 50, 100);
        var dense = WorldTerrainQuality.Grass("homo-sapiens", "dense", false, "padrao", 100, 50, 100);
        var closeHorizon = WorldTerrainQuality.Grass("homo-sapiens", "dense", false, "padrao", 0, 150, 45);
        check("Grass sliders vary density and ranges independently with overlapping detail bands",
            sparse.NearDivisions < dense.NearDivisions && sparse.LawnDivisions < dense.LawnDivisions &&
            sparse.NearRange == 15 && sparse.Horizon == 72 && closeHorizon.NearRange < closeHorizon.Horizon);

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

        var coarse = palette.BuildGrassTile(1, 0, 15, 100, tileSize: 24);
        check("Distant grass tiles retain world coordinates on larger tiles",
            coarse.Length > 0 && coarse.Chunk(6).All(c => c[0] is >= 24 and < 48 && c[2] is >= 0 and < 24));
        palette.SetPaints([12, 4, 10000, 5]);
        check("Water suppresses vegetation even on otherwise grassy tiles",
            palette.BuildGrassTile(1, 0, 17, 100).Length == 0);
    }
}
