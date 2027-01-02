using Ultima.Terrain;

// The engine keeps the waters drawn on the map with no scene, page or graphics card.
internal static class WorldWaterLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldEditOp Water(string revision, double x) =>
            new("paint", x, 0, 2, double.NaN, "water", double.NaN, double.NaN, double.NaN, [], revision, "{}");
        var surface = new TerrainSurface(flatHeight: 0);
        var log = new List<string>();
        var layer = new WorldWaterLayer<string>(water =>
        {
            log.Add("draw " + water.Id);
            return "disc " + water.Id;
        }, (disc, water) => log.Add($"place {disc} at {water.Op.X}"), disc => log.Add("drop " + disc));

        layer.Sync([Water("1", 0), Water("2", 9)], surface, (_, _) => 2);
        check("Each new water is drawn once and placed", log.SequenceEqual(
            ["draw water:1", "place disc water:1 at 0", "draw water:2", "place disc water:2 at 9"]));
        check("A drawing tells which water it is", layer.Of("disc water:2")?.Op.X == 9 && layer.Of("ground") is null);

        log.Clear();
        layer.Sync([Water("1", 0), Water("2", 9)], surface, (_, _) => 5);
        check("Water kept on the map follows the ground without being drawn again",
            log.SequenceEqual(["place disc water:1 at 0", "place disc water:2 at 9"]) &&
            Math.Abs(layer.Of("disc water:1")!.Level - 5 - WorldWaters.Lift) < 1e-9);

        log.Clear();
        layer.Sync([Water("2", 9)], surface, (_, _) => 5);
        check("Water that left the map is removed", log.SequenceEqual(["drop disc water:1", "place disc water:2 at 9"]) &&
            layer.Drawn.Count == 1 && layer.Of("disc water:1") is null);
        check("Things float only on the water still there",
            layer.Float(0, 0, 5) == 5 && Math.Abs(layer.Float(9, 0, 5) - 5 - WorldWaters.Lift) < 1e-9);
    }
}
