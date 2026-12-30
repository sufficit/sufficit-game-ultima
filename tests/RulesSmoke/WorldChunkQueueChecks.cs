using Ultima.Terrain;

// Which ground chunk comes next is decided with no scene, page or graphics card.
internal static class WorldChunkQueueChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var queue = new WorldChunkQueue();
        var chunks = new Dictionary<(int X, int Z), int>();
        const double size = TerrainSurface.Chunk;
        queue.CentreOn(size * .4, -size * .4);
        check("The ground starts at the player's chunk", queue.NearestMissing(chunks) == (0, 0));
        while (chunks.Count < 100 && queue.NearestMissing(chunks) is { } missing) chunks[missing] = 0;
        check("The ground window holds 5 by 5 chunks", chunks.Count == 25 && chunks.Keys.All(queue.Wants));
        check("Only the rim of the window can wait for its paint",
            queue.CanWait((2, 0)) && queue.CanWait((-1, -2)) && !queue.CanWait((1, 1)));
        check("A chunk leaves two chunks outside the window",
            !queue.Wants((3, 0)) && !queue.Left((3, 0)) && queue.Left((4, 0)) && queue.Left((0, -4)));
        check("With nothing marked no chunk is built again",
            queue.TakeStale(chunks) is null && queue.NextRepaint(chunks, (0, 0)) is null);

        queue.Mark(chunks, [size, 0, 1, 0], gradual: false);
        check("An edit marks only the chunk it touches, once",
            queue.TakeStale(chunks) == (1, 0) && queue.TakeStale(chunks) is null);

        queue.Mark(chunks, [size * 2, 0, 1, 0, 0, size, 1, 1], gradual: true);
        check("The nearest marked chunk is painted first", queue.NextRepaint(chunks, null) == (0, 1));
        check("A chunk already started is finished first", queue.NextRepaint(chunks, (2, 0)) == (2, 0));
        check("A started chunk that is not marked gives way", queue.NextRepaint(chunks, (1, 1)) == (0, 1));
        queue.Painted((0, 1));
        check("A painted chunk is not painted again", queue.NextRepaint(chunks, (0, 1)) == (2, 0));

        queue.Mark(chunks, [size * 2, 0, 1, 0], gradual: false);
        check("Building a chunk at once also settles its paint",
            queue.TakeStale(chunks) == (2, 0) && queue.NextRepaint(chunks, null) is null);

        queue.MarkAll(chunks);
        chunks.Remove((0, 0));
        check("A marked chunk that left the scene is forgotten",
            queue.NextRepaint(chunks, (0, 0)) is { } next && next != (0, 0) && chunks.ContainsKey(next));
    }
}
