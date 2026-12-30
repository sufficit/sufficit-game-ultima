using System.Numerics;

namespace Ultima.Terrain;

/// <summary>The shortest turn that points a joint at its goal.</summary>
internal static class WorldJointTurn
{
    /// <summary>
    /// The turn from one direction to another, of any length; null when either is too short to have a direction.
    /// Opposite directions have no single shortest turn: with <paramref name="flip"/> the joint makes half a turn
    /// around any axis across them, otherwise there is no turn.
    /// </summary>
    internal static Quaternion? Between(Vector3 from, Vector3 to, bool flip)
    {
        if (from.LengthSquared() < 1e-10f || to.LengthSquared() < 1e-10f) return null;
        (from, to) = (Vector3.Normalize(from), Vector3.Normalize(to));
        var dot = Vector3.Dot(from, to);
        if (flip && dot < -.9999f)
        {
            var across = Vector3.Cross(Vector3.UnitX, from);
            if (across.LengthSquared() < 1e-6f) across = Vector3.Cross(Vector3.UnitY, from);
            return Quaternion.CreateFromAxisAngle(Vector3.Normalize(across), MathF.PI);
        }
        var w = 1 + dot;
        return w < 1e-6f ? null : Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), w));
    }
}
