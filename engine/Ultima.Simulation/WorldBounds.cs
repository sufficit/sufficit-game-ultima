namespace Ultima.Terrain;

/// <summary>How far the open world reaches from its centre, for walking, saved poses and ground cover alike.</summary>
internal static class WorldBounds
{
    /// <summary>Distance from the centre to each edge, in metres.</summary>
    internal const double Half = 400;

    /// <summary>Whether a point lies in the world, edges included; a coordinate that is not a number never does.</summary>
    internal static bool Contains(double x, double z) => Math.Abs(x) <= Half && Math.Abs(z) <= Half;
}
