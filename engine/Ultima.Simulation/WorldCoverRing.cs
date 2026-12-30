namespace Ultima.Terrain;

/// <summary>
/// One layer of ground cover around the player (near grass, lawn or far grass): which tiles to build, drop, show or
/// build again. The view keeps the tiles it drew and passes them in; asking on every frame reserves no memory.
/// </summary>
/// <param name="Size">Side of a tile. Tile (0, 0) covers 0 to this size on both axes.</param>
/// <param name="Reach">Farthest tile centre to build, from the player.</param>
/// <param name="Spare">How far past the reach a built tile is kept.</param>
internal readonly record struct WorldCoverRing(int Size, double Reach, double Spare)
{
    internal static WorldCoverRing Near(double range) => new(8, range + 8, 6);

    internal static WorldCoverRing Lawn(double range) => new(4, range + 4 * .72, 4);

    internal static WorldCoverRing Far(double range) => new(24, range + 24 * Math.Sqrt(.5), 6);

    /// <summary>
    /// Whether the lawn builds before the near grass in this frame. A frame builds one tile at most, so one frame in
    /// three starts with the lawn and neither layer waits for the other to finish.
    /// </summary>
    internal static bool LawnFirst(int frame) => frame % 3 == 1;

    /// <summary>The nearest tile within reach that is not built yet, or null.</summary>
    internal (int X, int Z)? NearestMissing<T>(Dictionary<(int X, int Z), T> tiles, double x, double z) =>
        WorldTileWindow.NearestMissing(tiles, x, z, Size, Reach);

    /// <summary>Whether a built tile is far enough from the player to drop.</summary>
    internal bool Left((int X, int Z) tile, double x, double z) => Distance(tile, x, z) > Reach + Spare;

    /// <summary>Whether the tile's centre is within reach of the player.</summary>
    internal bool Within((int X, int Z) tile, double x, double z) => Distance(tile, x, z) <= Reach;

    /// <summary>
    /// Whether any part of the tile lies between the two distances from the player. Blades have no height closer than
    /// <paramref name="inner"/> or past <paramref name="range"/>, so other tiles need no drawing.
    /// </summary>
    internal bool Crosses((int X, int Z) tile, double x, double z, double inner, double range)
    {
        var half = Size / 2.0;
        double dx = Math.Abs((tile.X + .5) * Size - x), dz = Math.Abs((tile.Z + .5) * Size - z);
        return double.Hypot(Math.Max(0, dx - half), Math.Max(0, dz - half)) < range && double.Hypot(dx + half, dz + half) > inner;
    }

    // Far blades start to grow at this share of the near grass's range, where the near blades start to shrink.
    private const double FarStart = .64;

    /// <summary>Whether a tile of far grass holds any blade to draw, given how far the near and the far grass go.</summary>
    internal bool ShowsFar((int X, int Z) tile, double x, double z, double near, double range) =>
        Crosses(tile, x, z, near * FarStart, range);

    /// <summary>Whether any of these brushes ([x, z, radius, geometry flag] each) reaches the tile.</summary>
    internal bool Touched((int X, int Z) tile, double[] brushes)
    {
        for (var i = 0; i + 3 < brushes.Length; i += 4)
            if (Distance(tile, brushes[i], brushes[i + 1]) <= brushes[i + 2] + Size) return true;
        return false;
    }

    /// <summary>
    /// First and last tile, on one axis, to build again with a ground chunk. Includes the neighbours, because strips and
    /// blades extend beyond their sample positions. Chunks are centred on their coordinates, and a tile size need not divide one.
    /// </summary>
    internal (int First, int Last) Over(int chunk) =>
        ((int)Math.Floor((chunk - .5) * TerrainSurface.Chunk / Size) - 1, (int)Math.Floor((chunk + .5) * TerrainSurface.Chunk / Size));

    private double Distance((int X, int Z) tile, double x, double z) =>
        double.Hypot((tile.X + .5) * Size - x, (tile.Z + .5) * Size - z);
}
