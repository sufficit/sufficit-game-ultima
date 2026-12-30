using Ultima.Terrain;

// Which tiles of grass surround the player is decided with no scene, page or graphics card.
internal static class WorldCoverRingChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var near = WorldCoverRing.Near(20);
        var tiles = new Dictionary<(int X, int Z), int>();
        check("The grass starts at the player's tile", near.NearestMissing(tiles, 1, 1) == (0, 0));
        while (tiles.Count < 1000 && near.NearestMissing(tiles, 1, 1) is { } missing) tiles[missing] = 0;
        check("The near grass fills its reach and nothing else",
            tiles.Count is > 1 and < 1000 && tiles.Keys.All(tile => near.Within(tile, 1, 1)));
        check("A near tile just past the reach is kept", !near.Within((3, 2), 1, 1) && !near.Left((3, 2), 1, 1));
        check("A near tile far past the reach is dropped", near.Left((4, 0), 1, 1));

        var lawn = WorldCoverRing.Lawn(10);
        check("A lawn tile just past the reach is kept but hidden", !lawn.Within((3, 0), 0, 0) && !lawn.Left((3, 0), 0, 0));
        check("A lawn tile far past the reach is dropped", lawn.Left((4, 0), 0, 0));

        check("The lawn builds first in one frame of every three",
            Enumerable.Range(0, 60).Count(WorldCoverRing.LawnFirst) == 20);
        check("The near grass goes first in the two frames between lawn turns",
            WorldCoverRing.LawnFirst(1) && !WorldCoverRing.LawnFirst(2) && !WorldCoverRing.LawnFirst(3) && WorldCoverRing.LawnFirst(4));

        var far = WorldCoverRing.Far(60);
        check("Far grass hides wholly inside the near grass",
            far.Crosses((0, 0), 12, 12, 12.8, 60) && !far.Crosses((0, 0), 12, 12, 20, 60));
        check("Far grass hides wholly past the horizon",
            far.Crosses((2, 0), 12, 12, 12.8, 60) && !far.Crosses((3, 0), 12, 12, 12.8, 60));

        check("Far grass shows from where the near grass starts to shrink",
            far.ShowsFar((0, 0), 12, 12, 26, 60) && !far.ShowsFar((0, 0), 12, 12, 27, 60));
        check("Far grass past the horizon does not show",
            far.ShowsFar((2, 0), 12, 12, 20, 60) && !far.ShowsFar((3, 0), 12, 12, 20, 60));

        check("An edit reaches the tiles around its brush",
            near.Touched((0, 0), [20, 4, 8, 0]) && !near.Touched((0, 0), [21, 4, 8, 0]));
        check("Any brush of an edit counts, and none means no change",
            near.Touched((0, 0), [900, 900, 1, 0, 4, 4, 1, 0]) && !near.Touched((0, 0), []));

        const double half = TerrainSurface.Chunk * .5;
        check("A ground chunk covers its tiles and the ones before it", new[] { near, lawn, far }.All(ring =>
        {
            var (first, last) = ring.Over(0);
            return first * ring.Size <= -half - ring.Size && last * ring.Size <= half && (last + 1) * ring.Size > half;
        }));
    }
}
