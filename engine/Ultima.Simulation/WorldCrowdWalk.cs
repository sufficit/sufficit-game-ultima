using System.Numerics;
using Ultima.Models.Core;

namespace Ultima.Terrain;

/// <summary>
/// The walk of a crowd, read back from the matrices baked in its model: each limb turns around X at the height of its
/// joint. A renderer only needs the height, the times and the turns to move its own joints.
/// </summary>
internal static class WorldCrowdWalk
{
    /// <summary>When each frame plays, in seconds. The clip repeats, so its first frame also closes it.</summary>
    internal static float[] Times(SkeletalClip walk)
    {
        var times = new float[walk.Frames + 1];
        for (var frame = 0; frame < times.Length; frame++) times[frame] = (float)frame / walk.Fps;
        return times;
    }

    /// <summary>
    /// The height one limb turns at and its turn in every frame of <see cref="Times"/>, for a renderer that mirrors Z:
    /// the mirror reverses the turn.
    /// </summary>
    internal static (float Pivot, Quaternion[] Turns) Limb(SkeletalClip walk, int bone)
    {
        var stride = (walk.Bones + 1) * 16;
        var turns = new Quaternion[walk.Frames + 1];
        float pivot = 0, widest = 0;
        for (var frame = 0; frame < turns.Length; frame++)
        {
            var m = walk.Matrices.AsSpan(frame % walk.Frames * stride + bone * 16, 16);
            // The widest turn gives the height with the least rounding.
            if (Math.Abs(m[6]) > widest) (widest, pivot) = (Math.Abs(m[6]), -m[14] / m[6]);
            turns[frame] = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.Atan2(m[6], m[5]));
        }
        return (pivot, turns);
    }
}
