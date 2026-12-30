using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Decides how each finger segment bends: about an axis across its own length and the palm, by a rest curl plus the
/// gait's angle. The first segment of each finger also turns toward the middle finger within the palm.
/// </summary>
internal static class PlayerFingerCurl
{
    internal const int Segments = 3;
    private const int Thumb = 4;
    private static readonly float[][] Curls =
        [[.15f, .25f, .10f], [.19f, .29f, .13f], [.23f, .34f, .15f], [.28f, .38f, .17f], [.08f, .13f, .07f]];

    /// <summary>The digits in the order the other calls number them.</summary>
    internal static readonly string[] Digits = ["index", "middle", "ring", "pinky", "thumb"];

    /// <summary>The palm's outward direction in actor space, from the joints of a hand (0 left, 1 right) in the bind pose.</summary>
    internal static Vector3 Palm(int hand, Vector3 wrist, Vector3 index, Vector3 middle, Vector3 pinky)
    {
        var palm = Vector3.Normalize(Vector3.Cross(index - pinky, middle - wrist));
        // The palm faces the body: the left hand's inward side is +X in actor space, the right hand's -X.
        return Vector3.Dot(palm, new Vector3(hand == 0 ? 1 : -1, 0, 0)) < 0 ? -palm : palm;
    }

    /// <summary>A direction flattened into the palm's plane.</summary>
    internal static Vector3 Planar(Vector3 direction, Vector3 palm) =>
        Vector3.Normalize(direction - palm * Vector3.Dot(direction, palm));

    /// <summary>
    /// The curl axis of a segment and its turn at rest, both in the bone's own frame. <paramref name="inverse"/> takes
    /// actor space to the bone, and <paramref name="forward"/> is the middle finger's direction within the palm.
    /// </summary>
    internal static (Vector3 Axis, Quaternion Turn) Segment(int digit, int segment, Vector3 along, Vector3 palm, Vector3 forward, Matrix4x4 inverse)
    {
        var localPalm = Vector3.TransformNormal(palm, inverse);
        var axis = Vector3.Normalize(Vector3.Cross(Vector3.TransformNormal(along, inverse), localPalm));
        if (segment != 0 || digit == Thumb) return (axis, Quaternion.Identity);
        // Bring the fingers toward the middle finger within the palm plane.
        var direction = Planar(along, palm);
        var separation = MathF.Atan2(Vector3.Dot(palm, Vector3.Cross(direction, forward)), Vector3.Dot(direction, forward));
        var handedness = inverse.GetDeterminant() < 0 ? -1 : 1;
        return (axis, Quaternion.CreateFromAxisAngle(Vector3.Normalize(localPalm), handedness * Math.Clamp(separation * .80f, -.28f, .28f)));
    }

    /// <summary>The bend of a segment, in radians, for the gait's angle; the thumb follows the gait less.</summary>
    internal static float Bend(int digit, int segment, double gait) =>
        Curls[digit][segment] + (float)gait * (digit == Thumb ? .38f : 1);
}
