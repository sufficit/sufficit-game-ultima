using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    // Actor-space rest orientations are independent of when the asynchronous skin is loaded.
    internal IEnumerable<(string Bone, Node Driver, Matrix4x4 Neutral, Matrix4x4 Correction)> CastDrivers()
    {
        yield return ("spine_01", _upper, Matrix4x4.Identity, Matrix4x4.Identity);
        yield return ("head", _head, Matrix4x4.Identity, Matrix4x4.Identity);
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? "_l" : "_r";
            var sign = i == 0 ? 1 : -1;
            var shoulders = Matrix4x4.CreateFromQuaternion(Euler(0, 0, -.055 * sign));
            var arm = Matrix4x4.CreateRotationZ(.575f * sign);
            var elbow = arm * Matrix4x4.CreateFromQuaternion(Euler(.59, 0, 0));
            yield return ("upperarm" + side, _shoulders[i], shoulders, arm);
            yield return ("lowerarm" + side, _elbows[i], shoulders, elbow);
            yield return ("thigh" + side, _hips[i], Matrix4x4.Identity, Matrix4x4.Identity);
            yield return ("calf" + side, _knees[i], Matrix4x4.Identity, Matrix4x4.Identity);
            yield return ("foot" + side, _ankles[i], Matrix4x4.Identity, Matrix4x4.Identity);
        }
    }

    // Only the visible joints slide onto the cushion. The collision root stays on the open floor.
    internal void SeatCast(WorldCastPose pose)
    {
        var offset = new Vector3(0, -pose.Drop, (float)-pose.Slide);
        _upper.Translation = Flip(_pivots[_upper]) + offset;
        for (var side = 0; side < 2; side++)
        {
            _hips[side].Translation = Flip(_pivots[_hips[side]]) + offset;
            _elbows[side].Rotation = Euler(pose.Elbow, 0, 0);
        }
        if (pose.Slide == 0) return;
        Legs(WorldCastPose.SeatedLegs);
        _shoulders[0].Rotation = _shoulders[1].Rotation = Euler(WorldCastPose.SeatedShoulder, 0, 0);
    }

    // Adds a stance to the idle pose Upper has just written, so breathing goes on. It must not allocate.
    internal void StandCast(in WorldCastStance stance, double weight)
    {
        _upper.Rotation = Euler(_pitches[0] + stance.Torso * weight, _torsoY, _torsoZ);
        _head.Rotation = Euler(_headX + stance.Head * weight, 0, _headZ);
        if (!_limbs) return;
        for (var side = 0; side < 2; side++)
        {
            var arm = side == 0 ? stance.Left : stance.Right;
            var sign = side == 0 ? 1 : -1;
            _shoulders[side].Rotation = Euler(_pitches[side == 0 ? 1 : 5] + arm.Pitch * weight, 0, -sign * (.055 + arm.Open * weight));
            _elbows[side].Rotation = Euler(arm.Elbow * weight, sign * arm.Turn * weight, 0);
        }
    }
}
