namespace Ultima.Terrain;

/// <summary>
/// Which tile of the window around the player to build next. The scene asks on every frame for each streamed layer
/// (ground, lawn, near and far grass), so a search reserves no memory.
/// </summary>
internal static class WorldTileWindow
{
    /// <summary>
    /// The missing tile whose centre is nearest to the point and at most <paramref name="reach"/> away, or null when the
    /// window is complete. Tile (0, 0) covers 0 to <paramref name="size"/> on both axes.
    /// </summary>
    internal static (int X, int Z)? NearestMissing<T>(Dictionary<(int X, int Z), T> tiles, double x, double z, int size, double reach)
    {
        (int X, int Z)? next = null;
        var nearest = double.MaxValue;
        int firstX = (int)Math.Floor((x - reach) / size), lastX = (int)Math.Floor((x + reach) / size);
        int firstZ = (int)Math.Floor((z - reach) / size), lastZ = (int)Math.Floor((z + reach) / size);
        for (var tileZ = firstZ; tileZ <= lastZ; tileZ++)
        for (var tileX = firstX; tileX <= lastX; tileX++)
        {
            var distance = double.Hypot((tileX + .5) * size - x, (tileZ + .5) * size - z);
            if (distance > reach || distance >= nearest || tiles.ContainsKey((tileX, tileZ))) continue;
            (next, nearest) = ((tileX, tileZ), distance);
        }
        return next;
    }

    /// <summary>The missing tile nearest to the centre tile in the square of <paramref name="view"/> tiles to each side, or null.</summary>
    internal static (int X, int Z)? NearestMissingInSquare<T>(Dictionary<(int X, int Z), T> tiles, int centreX, int centreZ, int view)
    {
        (int X, int Z)? next = null;
        var nearest = int.MaxValue;
        for (var dz = -view; dz <= view; dz++)
        for (var dx = -view; dx <= view; dx++)
        {
            var key = (centreX + dx, centreZ + dz);
            var distance = dx * dx + dz * dz;
            if (distance < nearest && !tiles.ContainsKey(key)) (next, nearest) = (key, distance);
        }
        return next;
    }
}
