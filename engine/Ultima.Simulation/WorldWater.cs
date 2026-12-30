namespace Ultima.Terrain;

/// <summary>One painted water surface: its brush, its height and its current in metres per second.</summary>
internal sealed record WorldWater(string Id, WorldEditOp Op, double Level, double East, double North)
{
    /// <summary>Whether the water stands still.</summary>
    internal bool Still => East == 0 && North == 0;
}
