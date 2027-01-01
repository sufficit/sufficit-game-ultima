using Ultima.Terrain;

// Where the map's marks stand and which are drawn again is decided with no scene, page or graphics card.
internal static class WorldMapPlacesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var marks = new WorldMapMarks();
        var tiles = marks.UpdateTiles("""{"1,2":{"type":"path"},"3,4":{"type":"house"}}""");
        check("Only cells that leave a mark are shown", tiles.Changed.SequenceEqual([new WorldMapTile(1, 2, "path")]));
        check("A cell whose new type leaves no mark loses the one it had",
            marks.UpdateTiles("""{"1,2":{"type":"house"}}""").Gone.SequenceEqual([(1L, 2L)]));

        static string Job(int cx, string owner, string progress) =>
            $$"""[{"id":"a","cx":{{cx}},"cz":5,"ownerName":"{{owner}}","progress":{{progress}}}]""";
        var first = marks.UpdateJobs(Job(1, "José", "0.5")).Changed;
        check("A new job has its line written, without accents",
            first.SequenceEqual([new WorldMapMarks.JobMark("a", 1, 5, "Jose - 50%", true)]));
        check("A job that only changes its cell keeps its line",
            marks.UpdateJobs(Job(2, "José", "0.5")).Changed.SequenceEqual([new WorldMapMarks.JobMark("a", 2, 5, "Jose - 50%", false)]));
        check("A job that advances has its line written again",
            marks.UpdateJobs(Job(2, "José", "0.6")).Changed is [{ Line: "Jose - 60%", Rewritten: true }]);
        var gone = marks.UpdateJobs("[]").Gone;
        check("A job that left and came back has its line written again",
            gone.SequenceEqual(["a"]) && marks.UpdateJobs(Job(2, "José", "0.6")).Changed is [{ Rewritten: true }]);

        check("A mark stands over the middle of its cell, above the ground there",
            WorldMapMarks.Place(3, -2, .5, (x, z) => x + z) == (12, 4.5, -8));
    }
}
