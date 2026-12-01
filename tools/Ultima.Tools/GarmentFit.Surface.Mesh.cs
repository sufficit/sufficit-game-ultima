using System.Numerics;

namespace Ultima.Tools;

internal static partial class GarmentFit
{
    /// <summary>Positions and triangle corners of one mesh, with its position and normal accessors.</summary>
    private sealed record Surface(int Position, int Normal, Vector3[] Points, int[] Triangles);
}
