using Ultima.Terrain;

// A ground chunk painted over several frames is the same as one painted at once, with no scene or graphics card.
internal static class WorldChunkPainterChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround();
        var parts = new WorldFrameParts(WorldChunkPainter.PartNames);
        parts.Begin();
        var painter = new WorldChunkPainter();
        check("Without a chunk started there is nothing to paint", painter.Chunk is null && painter.Advance(parts) is null);

        painter.Start(ground, (1, 0), tiles: false, lawn: false, parts);
        check("The painter tells which chunk is in progress", painter.Chunk == (1, 0));
        var (plain, frames) = Finish(painter, parts);
        check("Ground without tiles has colours and heights, but no tile weights",
            frames >= 26 && plain is { Blend: null, Heights.Ready: true } && plain.Planes.SequenceEqual(AtOnce(ground, 1, false)));
        check("A finished chunk leaves the painter free", painter.Chunk is null && painter.Advance(parts) is null);

        painter.Start(ground, (1, 0), tiles: true, lawn: true, parts);
        var (tiled, tiledFrames) = Finish(painter, parts);
        var planes = AtOnce(ground, 1, true);
        check("Ground with tiles takes its weights last and matches the one painted at once",
            tiledFrames >= 34 && tiled is { Blend: not null } && tiled.Planes.SequenceEqual(planes) && tiled.Blend.Data.SequenceEqual(
                TerrainGroundSplat.Weights(planes, WorldChunkPainter.Side, true, WorldChunkPainter.HasGrain(planes, true))));

        painter.Start(ground, (0, 0), tiles: true, lawn: true, parts);
        painter.Advance(parts);
        painter.Discard();
        check("An edit of the ground drops the chunk in progress", painter.Chunk is null && painter.Advance(parts) is null);

        painter.Start(ground, (0, 0), tiles: true, lawn: true, parts);
        painter.Advance(parts);
        painter.Start(ground, (1, 0), tiles: false, lawn: false, parts);
        check("Starting another chunk replaces the one in progress",
            painter.Chunk == (1, 0) && Finish(painter, parts).Paint is { Blend: null } other && other.Planes.SequenceEqual(plain!.Planes));

        var queue = new WorldChunkQueue();
        var chunks = new Dictionary<(int X, int Z), int> { [(0, 0)] = 0 };
        queue.CentreOn(0, 0);
        check("A missing chunk already started is finished before a nearer one",
            queue.FinishFirst(chunks, (1, 0), (2, 0)) == (2, 0) && queue.FinishFirst(chunks, (1, 0), null) == (1, 0));
        check("A started chunk that was built or left the window gives way",
            queue.FinishFirst(chunks, (1, 0), (0, 0)) == (1, 0) && queue.FinishFirst(chunks, (1, 0), (3, 0)) == (1, 0));
    }

    private static byte[] AtOnce(WorldGround ground, int cx, bool detailed) =>
        ground.Palette.Rasterize(cx, 0, WorldChunkPainter.Samples, WorldChunkPainter.Gutter, detailed);

    // A slow machine takes more frames, never fewer.
    private static (WorldChunkPaint? Paint, int Frames) Finish(WorldChunkPainter painter, WorldFrameParts parts)
    {
        for (var frames = 1; frames <= 1000; frames++)
            if (painter.Advance(parts) is { } paint) return (paint, frames);
        return (null, 1000);
    }
}
