using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The grid of points laid over a shrub's model to bend it (WorldShrubTouch.Branch). Each leaf follows the three points
/// around its stem attachment, and the part of it that does not flex stays with the root.
/// </summary>
/// <param name="min">Lowest corner of the shrub's model.</param>
/// <param name="max">Highest corner of the shrub's model.</param>
internal sealed class WorldShrubGrid(Vector3 min, Vector3 max)
{
    /// <summary>Points along each side.</summary>
    internal const int Side = 5;

    /// <summary>The point that never moves, after those of the grid.</summary>
    internal const int Root = Side * Side;

    /// <summary>Points of the grid and the root.</summary>
    internal const int Count = Root + 1;

    private readonly Vector3 _cell = Vector3.Max((max - min) / (Side - 1), new(1e-4f));

    /// <summary>Where a point of the grid lies on the ground, in shrub-local metres.</summary>
    internal (float X, float Z) At(int point) => (min.X + point % Side * _cell.X, min.Z + point / Side * _cell.Z);

    /// <summary>
    /// The three points a leaf attached at <paramref name="anchor"/> follows, and the share of each; the last share is
    /// the root's.
    /// </summary>
    internal (int A, int B, int C, Vector4 Shares) Follow(Vector3 anchor)
    {
        var u = Math.Clamp((anchor.X - min.X) / _cell.X, 0, Side - 1);
        var v = Math.Clamp((anchor.Z - min.Z) / _cell.Z, 0, Side - 1);
        int column = Math.Min((int)u, Side - 2), row = Math.Min((int)v, Side - 2);
        (u, v) = (u - column, v - row);
        var corner = row * Side + column;
        var flex = WorldShrubTouch.Smooth(.025f, .30f, anchor.Y);
        // The cell's two triangles share the diagonal, so neighbouring stems stay joined.
        return (corner, u >= v ? corner + 1 : corner + Side, corner + Side + 1,
            new Vector4(1 - MathF.Max(u, v), MathF.Abs(u - v), MathF.Min(u, v), 0) * flex + new Vector4(0, 0, 0, 1 - flex));
    }
}
