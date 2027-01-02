using Ultima.Terrain;

// The engine keeps the map's marks drawn with no scene, page or graphics card.
internal static class WorldMapMarkLayerChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var log = new List<string>();
        var rings = 0;
        var layer = new WorldMapMarkLayer<string>(tile => "disc " + tile.Type, () => "ring " + ++rings, text => "line " + text,
            (drawn, x, z, lift) => log.Add(FormattableString.Invariant($"{drawn} at {x},{z} +{lift}")), drawn => log.Add("drop " + drawn));

        layer.SyncTiles("""{"1,2":{"type":"path"},"3,4":{"type":"house"}}""");
        check("A finished cell gets its disc just above the ground, and a type without a mark gets none",
            log.SequenceEqual(["disc path at 1,2 +0.05"]) && layer.Tiles.Count == 1);

        log.Clear();
        layer.SyncTiles("""{"1,2":{"type":"path"}}""");
        check("A cell that did not change is not drawn again", log.Count == 0);
        layer.SyncTiles("""{"1,2":{"type":"rock"}}""");
        check("A cell of another type has its disc replaced",
            log.SequenceEqual(["drop disc path", "disc rock at 1,2 +0.05"]) && layer.Tiles[(1, 2)] == "disc rock");

        static string Job(int cx, string progress) => $$"""[{"id":"a","cx":{{cx}},"cz":5,"ownerName":"Ana","progress":{{progress}}}]""";
        log.Clear();
        layer.SyncJobs(Job(1, "0.5"));
        check("A new job gets a ring with its line above",
            log.SequenceEqual(["ring 1 at 1,5 +0.3", "line Ana - 50% at 1,5 +1.5"]));
        log.Clear();
        layer.SyncJobs(Job(2, "0.5"));
        check("A job that only changes its cell moves and keeps its ring and line",
            log.SequenceEqual(["ring 1 at 2,5 +0.3", "line Ana - 50% at 2,5 +1.5"]));
        log.Clear();
        layer.SyncJobs(Job(2, "0.6"));
        check("A job that advances replaces only its line",
            log.SequenceEqual(["drop line Ana - 50%", "ring 1 at 2,5 +0.3", "line Ana - 60% at 2,5 +1.5"]));

        log.Clear();
        layer.Settle();
        check("Every mark is placed again after the ground changes",
            log.SequenceEqual(["disc rock at 1,2 +0.05", "ring 1 at 2,5 +0.3", "line Ana - 60% at 2,5 +1.5"]));

        log.Clear();
        layer.SyncTiles("{}");
        layer.SyncJobs("[]");
        check("Cells and jobs that left the map lose their marks",
            log.SequenceEqual(["drop disc rock", "drop ring 1", "drop line Ana - 60%"]) && layer.Tiles.Count == 0 && layer.Jobs.Count == 0);
    }
}
