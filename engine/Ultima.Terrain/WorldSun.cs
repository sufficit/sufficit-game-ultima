using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The sun as a light of the Sufficit.Graphics scene. The renderer draws its default sun only while the scene has no
/// light at all, and the garden's lanterns are lights, so the sun travels as a directional light node. The renderer
/// reads such a node's travel direction as its local -Z carried through the node's world matrix.
/// </summary>
internal static class WorldSun
{
    /// <summary>
    /// Rotation that points local -Z along <paramref name="travel"/>, the direction the sunlight travels in renderer
    /// axes (any length), with local +Y as upright as it can be. A travel direction along Y is allowed.
    /// </summary>
    internal static Quaternion Rotation(Vector3 travel)
    {
        var back = -Vector3.Normalize(travel);
        // Local +Z points back at the sun; a world axis far from it gives the side direction.
        var reference = MathF.Abs(back.Y) > .9f ? Vector3.UnitX : Vector3.UnitY;
        var side = Vector3.Normalize(Vector3.Cross(reference, back));
        var above = Vector3.Cross(back, side);
        // Rows: the images of local X, Y and Z (System.Numerics transforms row vectors), so local -Z is the travel.
        var basis = new Matrix4x4(side.X, side.Y, side.Z, 0, above.X, above.Y, above.Z, 0, back.X, back.Y, back.Z, 0, 0, 0, 0, 1);
        return Quaternion.Normalize(Quaternion.CreateFromRotationMatrix(basis));
    }
}
