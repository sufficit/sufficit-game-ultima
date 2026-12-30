using Ultima.Terrain;

// The map's finished cells and running jobs are read with no scene, page or graphics card.
internal static class WorldMapMarksChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var tiles = WorldMapTile.ReadAll("""
            {"3,-4":{"type":"path"},"1":{"type":"pit"},"1,a":{"type":"pit"},"5,6":{"type":7},"7,8":2,"-1,0":{"type":"rock"}}
            """);
        check("Only map cells with a whole place and a type are read, in the server's order",
            tiles.SequenceEqual([new WorldMapTile(3, -4, "path"), new WorldMapTile(-1, 0, "rock")]));
        check("A tile list that is not an object marks nothing", WorldMapTile.ReadAll("[]").Count == 0);

        check("Pits, paths, water and rock leave a mark, and any other type leaves none",
            new[] { "pit", "path", "water", "rock" }.All(type => WorldMapTile.Color(type) is not null) &&
            WorldMapTile.Color("house") is null && WorldMapTile.Color("") is null);
        check("Only the mark of a rock hides the ground under it",
            WorldMapTile.Color("rock")?.W == 1 && new[] { "pit", "path", "water" }.All(type => WorldMapTile.Color(type)?.W < 1));

        var jobs = WorldMapJob.ReadAll("""
            [{"id":"a","cx":2,"cz":-3,"ownerName":"Ana","progress":0.426},
             {"id":"","cx":1,"cz":1},{"id":"b","cx":1},{"cx":1,"cz":1},9,
             {"id":"c","cx":0,"cz":5,"progress":4},{"id":"d","cx":0,"cz":6,"progress":-1},{"id":"e","cx":0,"cz":7}]
            """);
        check("Only jobs with an id and a cell are read, in the server's order", string.Join(',', jobs.Select(job => job.Id)) == "a,c,d,e");
        check("A job keeps its cell, its owner and its progress in whole percent", jobs[0] == new WorldMapJob("a", 2, -3, "Ana", 43));
        check("Progress stays from 0 to 100, and a job without an owner or progress says so",
            jobs[1].Percent == 100 && jobs[2].Percent == 0 && jobs[3] is { Owner: "?", Percent: 0 });
        check("A job list that is not an array marks nothing", WorldMapJob.ReadAll("{}").Count == 0);
        double[] lifts = [WorldMapTile.Lift, WorldMapJob.RingLift, WorldMapJob.LineLift];
        check("A cell's mark lies 5 cm above the ground, a job's ring 30 cm and its line 1.5 m", lifts.SequenceEqual([.05, .3, 1.5]));
    }
}
