using Ultima.Terrain;

// The search for the next ground or grass tile: nearest first, whole window filled, and no memory reserved per frame.
internal static class WorldTileWindowChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new Dictionary<(int X, int Z), object?>();
        var ordered = true;
        var last = 0;
        while (ground.Count < 100 && WorldTileWindow.NearestMissingInSquare(ground, 3, -2, 2) is { } tile)
        {
            var distance = (tile.X - 3) * (tile.X - 3) + (tile.Z + 2) * (tile.Z + 2);
            ordered &= distance >= last;
            last = distance;
            ground.Add(tile, null);
        }
        check("The ground window fills its 25 chunks from the player outwards", ordered && ground.Count == 25 && last == 8);

        const double x = -13.7, z = 5.2, reach = 30;
        const int size = 8;
        var grass = new Dictionary<(int X, int Z), object?>();
        var (sorted, previous) = (true, 0d);
        while (grass.Count < 1000 && WorldTileWindow.NearestMissing(grass, x, z, size, reach) is { } tile)
        {
            var distance = Distance(tile.X, tile.Z);
            sorted &= distance >= previous && distance <= reach;
            previous = distance;
            grass.Add(tile, null);
        }
        var expected = 0;
        for (var tz = -20; tz <= 20; tz++)
        for (var tx = -20; tx <= 20; tx++)
            if (Distance(tx, tz) <= reach) expected++;
        check($"The grass window fills every tile in reach, nearest first ({grass.Count} of {expected})", sorted && grass.Count == expected);

        grass.Remove((-2, 0));
        check("A removed tile is the next one built", WorldTileWindow.NearestMissing(grass, x, z, size, reach) == (-2, 0));
        grass.Add((-2, 0), null);

        var found = 0;
        void Search()
        {
            if (WorldTileWindow.NearestMissingInSquare(ground, 3, -2, 2) is not null) found++;
            if (WorldTileWindow.NearestMissing(grass, x, z, size, reach) is not null) found++;
            // Past the edge of the filled window, so the search also finds something.
            if (WorldTileWindow.NearestMissing(grass, x + size, z, size, reach) is null) found++;
        }
        for (var i = 0; i < 240; i++) Search();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) Search();
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"Ten seconds of ground and grass tile searches reserve no memory ({reserved} bytes)", reserved == 0 && found == 0);

        static double Distance(int tileX, int tileZ) => double.Hypot((tileX + .5) * size - x, (tileZ + .5) * size - z);
    }
}
