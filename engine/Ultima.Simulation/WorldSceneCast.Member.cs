namespace Ultima.Terrain;

internal sealed partial class WorldSceneCast
{
    /// <summary>One character: where it walks now, where it is going, and the corners left on the way.</summary>
    private sealed class Member
    {
        internal double X, Z, DestinationX, DestinationZ, DestinationYaw;
        internal bool Placed;
        internal double[]? Path;
        internal int Corner;
    }
}
