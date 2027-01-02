namespace Ultima.Terrain;

/// <summary>
/// The ground chunks built around the player. It keeps what the view drew for each one and decides which to drop,
/// build, paint over several frames or build again; the view only draws and removes them.
/// </summary>
/// <param name="build">Draws a chunk, with its paint when it was painted over several frames.</param>
/// <param name="drop">Removes what the view drew for a chunk.</param>
/// <param name="built">Told after a chunk is in place and the one it replaced is gone.</param>
internal sealed class WorldChunkLayer<T>(Func<(int X, int Z), WorldChunkPaint?, T> build, Action<T> drop,
    Action<(int X, int Z)>? built = null) where T : class
{
    private readonly WorldChunkQueue _queue = new();
    private readonly WorldChunkPainter _painter = new();
    private readonly HashSet<(int X, int Z)> _tunnels = [];

    /// <summary>The chunks kept. Change them only through the layer.</summary>
    internal Dictionary<(int X, int Z), T> Chunks { get; } = [];

    /// <summary>Whether a chunk is being painted over several frames.</summary>
    internal bool Painting => _painter.Chunk is not null;

    /// <summary>Whether a tunnel passed through this chunk when it was built.</summary>
    internal bool HasTunnel((int X, int Z) chunk) => _tunnels.Contains(chunk);

    /// <summary>
    /// One frame of the window centred on the player: drops the chunks that left it and builds or paints the next one.
    /// Returns whether there was work. Painting is most of a chunk's cost, so a chunk at the rim is painted over several
    /// frames, unless <paramref name="whole"/>; edited chunks and the ground next to the player are built at once.
    /// </summary>
    internal bool Advance(WorldGround ground, double x, double z, bool tiles, bool lawn, WorldFrameParts parts, bool whole = false)
    {
        _queue.CentreOn(x, z);
        // Removing entries keeps a dictionary's enumeration valid, so the frame needs no copy of the keys.
        foreach (var (key, _) in Chunks)
            if (_queue.Left(key)) Remove(ground, key);
        parts.Mark(WorldChunkPainter.WindowPart);

        // An edited chunk keeps its old mesh until the new one is built, so the ground never has a hole in it
        // (a click or a camera ray in that frame still meets terrain).
        if (_queue.TakeStale(Chunks) is { } stale)
        {
            Build(ground, stale, null);
            return true;
        }

        if (_queue.NearestMissing(Chunks) is not { } chunk) return Repaint(ground, tiles, lawn, parts);

        WorldChunkPaint? painted = null;
        if (!whole && _queue.CanWait(chunk))
        {
            chunk = _queue.FinishFirst(Chunks, chunk, _painter.Chunk);
            if (chunk != _painter.Chunk) _painter.Start(ground, chunk, tiles, lawn, parts);
            painted = _painter.Advance(parts);
            if (painted is null) return true;
        }

        Build(ground, chunk, painted);
        return true;
    }

    /// <summary>
    /// Marks the chunks under these brushes ([x, z, radius, geometry flag] each) to build again: over several frames
    /// when <paramref name="gradual"/>, otherwise at once. The chunk in progress starts over.
    /// </summary>
    internal void Edit(double[] brushes, bool gradual)
    {
        _painter.Discard();
        _queue.Mark(Chunks, brushes, gradual);
    }

    /// <summary>Marks every chunk to paint again over several frames, nearest first.</summary>
    internal void RepaintAll()
    {
        _painter.Discard();
        _queue.MarkAll(Chunks);
    }

    // Advances the chunk to paint again, a few rows per frame; returns whether there was one.
    private bool Repaint(WorldGround ground, bool tiles, bool lawn, WorldFrameParts parts)
    {
        var started = _painter.Chunk;
        if (_queue.NextRepaint(Chunks, started) is not { } key)
        {
            _painter.Discard();
            return false;
        }

        if (key != started) _painter.Start(ground, key, tiles, lawn, parts);
        if (_painter.Advance(parts) is not { } painted) return true;
        _queue.Painted(key);
        Build(ground, key, painted);
        return true;
    }

    // The chunk it replaces leaves only once the new one is drawn.
    private void Build(WorldGround ground, (int X, int Z) key, WorldChunkPaint? painted)
    {
        var old = Chunks.GetValueOrDefault(key);
        Chunks[key] = build(key, painted);
        if (ground.HasTunnel(key.X, key.Z)) _tunnels.Add(key);
        else _tunnels.Remove(key);
        if (old is not null) drop(old);
        built?.Invoke(key);
    }

    private void Remove(WorldGround ground, (int X, int Z) key)
    {
        if (!Chunks.Remove(key, out var drawn)) return;
        _tunnels.Remove(key);
        drop(drawn);
        ground.Visible.Forget(key.X, key.Z);
    }
}
