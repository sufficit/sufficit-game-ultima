using Ultima.Terrain;

// Which place a boot print takes and how it fades are decided with no scene, page or graphics card.
internal static class WorldFootprintsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var prints = new WorldFootprints(3, 8);
        check("Ground nobody walked on has no prints", prints.Visible == 0 && prints.Level(0) == -1);
        check("Prints take the free places in turn", prints.Stamp(1) == 0 && prints.Stamp(.5) == 1 && prints.Stamp(0) == 2);
        check("A stronger print is drawn at a higher level", prints.Level(0) == 7 && prints.Level(1) == 3);
        check("Even the faintest print is drawn", prints.Level(2) == 0 && prints.Visible == 3);
        check("A fourth print takes the oldest place", prints.Stamp(.5) == 0 && prints.Level(0) == 3 && prints.Visible == 3);

        check("A short frame waits for the next one", !prints.Advance(.03, 0));
        check("Waiting frames add up to one fade", prints.Advance(.05, 0));
        for (var i = 0; i < 60; i++) prints.Advance(1, 0);
        check("Every print fades away in the end", prints.Visible == 0 && prints.Level(0) == -1);
        prints.Stamp(1);
        prints.Clear();
        check("Clearing removes every print at once", prints.Visible == 0);

        check("Steps are followed up to ten metres on each axis",
            WorldFootprints.Near(10, -10, 0, 0) && !WorldFootprints.Near(10.1, 0, 0, 0) && !WorldFootprints.Near(0, -10.1, 0, 0));
        check("A hidden body leaves no steps, except the player's own",
            WorldFootprints.Follows(true, false, 1, 1, 0, 0) && !WorldFootprints.Follows(false, false, 1, 1, 0, 0)
            && WorldFootprints.Follows(false, true, 1, 1, 0, 0));
        check("A shown body far away leaves no steps", !WorldFootprints.Follows(true, false, 11, 0, 0, 0));
    }
}
