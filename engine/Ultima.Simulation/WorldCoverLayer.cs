namespace Ultima.Terrain;

/// <summary>
/// The tiles of one layer of ground cover already built around the player. It keeps what the view drew for each tile,
/// or null for a tile examined that grows nothing, and says when to drop, show or build again.
/// </summary>
/// <param name="drop">Takes what the view drew for a tile that left the layer.</param>
/// <param name="show">Shows or hides what the view drew. Without it, every kept tile stays as drawn.</param>
internal sealed class WorldCoverLayer<T>(Action<T> drop, Action<T, bool>? show = null) where T : class
{
    /// <summary>The tiles kept. Change them only through the layer.</summary>
    internal Dictionary<(int X, int Z), T?> Tiles { get; } = [];

    /// <summary>Tiles that hold something drawn.</summary>
    internal int Drawn => Tiles.Values.Count(drawn => drawn is not null);

    /// <summary>Tiles already examined that grow nothing.</summary>
    internal int Empty => Tiles.Values.Count(drawn => drawn is null);

    /// <summary>Drops the tiles left behind, shows those within reach and returns the next one to build, or null.</summary>
    internal (int X, int Z)? Advance(WorldCoverRing ring, double x, double z)
    {
        var next = ring.NearestMissing(Tiles, x, z);
        // Removing entries keeps a dictionary's enumeration valid, so the frame needs no copy of the tiles.
        foreach (var (tile, drawn) in Tiles)
        {
            if (ring.Left(tile, x, z)) Remove(tile);
            else if (drawn is not null) show?.Invoke(drawn, ring.Within(tile, x, z));
        }
        return next;
    }

    /// <summary>The same for far grass, which shows only between the near grass and the horizon.</summary>
    internal (int X, int Z)? AdvanceFar(WorldCoverRing ring, double x, double z, double near, double range)
    {
        var next = ring.NearestMissing(Tiles, x, z);
        foreach (var (tile, drawn) in Tiles)
        {
            if (ring.Left(tile, x, z)) Remove(tile);
            else if (drawn is not null) show?.Invoke(drawn, ring.ShowsFar(tile, x, z, near, range));
        }
        return next;
    }

    /// <summary>Keeps what the view drew for a tile, or null when nothing grows there.</summary>
    internal void Keep((int X, int Z) tile, T? drawn) => Tiles[tile] = drawn;

    /// <summary>Drops the tiles an edit of the ground reached, so that they build again.</summary>
    internal void Invalidate(WorldCoverRing ring, double[] brushes)
    {
        foreach (var (tile, _) in Tiles)
            if (ring.Touched(tile, brushes)) Remove(tile);
    }

    /// <summary>Drops the tiles over a ground chunk that changed, so that they build again.</summary>
    internal void Refresh(WorldCoverRing ring, int chunkX, int chunkZ)
    {
        if (Tiles.Count == 0) return;
        var (firstX, lastX) = ring.Over(chunkX);
        var (firstZ, lastZ) = ring.Over(chunkZ);
        for (var z = firstZ; z <= lastZ; z++)
        for (var x = firstX; x <= lastX; x++)
            Remove((x, z));
    }

    /// <summary>Drops every tile.</summary>
    internal void Clear()
    {
        foreach (var drawn in Tiles.Values)
            if (drawn is not null) drop(drawn);
        Tiles.Clear();
    }

    private void Remove((int X, int Z) tile)
    {
        if (Tiles.Remove(tile, out var drawn) && drawn is not null) drop(drawn);
    }
}
