namespace Ultima.Terrain;

/// <summary>
/// Which ground chunk around the player to drop, build or build again next. The view keeps the chunks it drew and
/// passes them in; asking on every frame reserves no memory.
/// </summary>
internal sealed class WorldChunkQueue
{
    /// <summary>Chunks kept to each side of the player's own: a window of 5 by 5.</summary>
    internal const int View = 2;

    // Edited during play: built again at once, before anything else.
    private readonly HashSet<(int X, int Z)> _stale = [];
    // Still drawn as before the tiles or the map's edit list arrived: painted over several frames, after the missing ones.
    private readonly HashSet<(int X, int Z)> _repaint = [];
    private int _centreX, _centreZ;

    /// <summary>Centres the window on the chunk that holds this point.</summary>
    internal void CentreOn(double x, double z)
    {
        _centreX = (int)Math.Floor(x / TerrainSurface.Chunk + .5);
        _centreZ = (int)Math.Floor(z / TerrainSurface.Chunk + .5);
    }

    /// <summary>Whether a built chunk is far enough to drop: two chunks outside the window.</summary>
    internal bool Left((int X, int Z) chunk) => Distance(chunk) > View + 1;

    /// <summary>Whether the window includes this chunk.</summary>
    internal bool Wants((int X, int Z) chunk) => Distance(chunk) <= View;

    /// <summary>Whether this chunk is far enough from the player to be painted over several frames.</summary>
    internal bool CanWait((int X, int Z) chunk) => Distance(chunk) >= View;

    /// <summary>
    /// Marks the built chunks these brushes ([x, z, radius, geometry flag] each) touch: to paint over several frames
    /// when <paramref name="gradual"/>, otherwise to build again at once.
    /// </summary>
    internal void Mark<T>(Dictionary<(int X, int Z), T> chunks, double[] brushes, bool gradual)
    {
        foreach (var (key, _) in chunks)
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (!WorldEditJournal.TouchesChunk(key.X, key.Z, brushes[i], brushes[i + 1], brushes[i + 2])) continue;
                (gradual ? _repaint : _stale).Add(key);
                break;
            }
    }

    /// <summary>Marks every built chunk to paint over several frames.</summary>
    internal void MarkAll<T>(Dictionary<(int X, int Z), T> chunks) => _repaint.UnionWith(chunks.Keys);

    /// <summary>Takes the nearest chunk to build again at once, or null.</summary>
    internal (int X, int Z)? TakeStale<T>(Dictionary<(int X, int Z), T> chunks)
    {
        if (Nearest(_stale, chunks) is not { } chunk) return null;
        _stale.Remove(chunk);
        _repaint.Remove(chunk);
        return chunk;
    }

    /// <summary>The nearest chunk of the window that is not built yet, or null.</summary>
    internal (int X, int Z)? NearestMissing<T>(Dictionary<(int X, int Z), T> chunks) =>
        WorldTileWindow.NearestMissingInSquare(chunks, _centreX, _centreZ, View);

    /// <summary>
    /// The missing chunk to paint: the nearest may change while the player walks, so the one already
    /// <paramref name="started"/> is finished first while it is still missing and wanted.
    /// </summary>
    internal (int X, int Z) FinishFirst<T>(Dictionary<(int X, int Z), T> chunks, (int X, int Z) nearest, (int X, int Z)? started) =>
        started is { } chunk && !chunks.ContainsKey(chunk) && Wants(chunk) ? chunk : nearest;

    /// <summary>
    /// The chunk to paint again, or null: the one already <paramref name="started"/> while it is still marked, otherwise
    /// the nearest. It stays marked until <see cref="Painted"/>.
    /// </summary>
    internal (int X, int Z)? NextRepaint<T>(Dictionary<(int X, int Z), T> chunks, (int X, int Z)? started)
    {
        var nearest = Nearest(_repaint, chunks);
        return started is { } chunk && _repaint.Contains(chunk) ? chunk : nearest;
    }

    /// <summary>Records that a chunk has its new paint.</summary>
    internal void Painted((int X, int Z) chunk) => _repaint.Remove(chunk);

    private int Distance((int X, int Z) chunk) => Math.Max(Math.Abs(chunk.X - _centreX), Math.Abs(chunk.Z - _centreZ));

    // Forgets the marked chunks that left the scene and finds the nearest of the others.
    private (int X, int Z)? Nearest<T>(HashSet<(int X, int Z)> marked, Dictionary<(int X, int Z), T> chunks)
    {
        (int X, int Z)? next = null;
        var nearest = int.MaxValue;
        // Removing entries keeps a set's enumeration valid.
        foreach (var chunk in marked)
        {
            if (!chunks.ContainsKey(chunk))
            {
                marked.Remove(chunk);
                continue;
            }
            int dx = chunk.X - _centreX, dz = chunk.Z - _centreZ;
            var distance = dx * dx + dz * dz;
            if (distance < nearest) (next, nearest) = (chunk, distance);
        }
        return next;
    }
}
