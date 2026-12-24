using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    /// <summary>Whether this body has the joints the carrying pose needs.</summary>
    internal bool CanCarry => HasAnatomy && _wrists[0] is not null && _wrists[1] is not null;

    internal Node Shoulder(int side) => _shoulders[side];

    internal Node Elbow(int side) => _elbows[side];

    internal Node UpperBody => _upper;

    /// <summary>Palm centre on the forearm's line, for a body without a drawn hand.</summary>
    internal Vector3 Palm(int side)
    {
        var elbow = _elbows[side].WorldMatrix.Translation;
        var wrist = (_wrists[side] ?? _elbows[side]).WorldMatrix.Translation;
        var forearm = wrist - elbow;
        return forearm.LengthSquared() > 0 ? wrist + Vector3.Normalize(forearm) * .075f : wrist;
    }

    /// <summary>
    /// Blends the engine's carrying pose (WorldCarry.Advance) over the gait and posture of this frame.
    /// <paramref name="closure"/> is the yaw that brings each palm onto the object.
    /// </summary>
    internal void Carry(double[] pose, double[] closure)
    {
        double Mix(double from, double to) => from + (to - from) * pose[4];
        _upper.Rotation = Euler(_pitches[0] + pose[1], _torsoY, _torsoZ);
        for (var side = 0; side < 2; side++)
        {
            var arm = 1 + side * 4;
            _shoulders[side].Rotation = Euler(Mix(_pitches[arm], pose[2]), closure[side], side == 0 ? -.055 : .055);
            _elbows[side].Rotation = Euler(Mix(_pitches[arm + 1], pose[3]), 0, 0);
            if (_wrists[side] is { } wrist) wrist.Rotation = Euler(Mix(_wristPitches[side], pose[6]), 0, 0);
            for (var joint = side * 3; joint < side * 3 + 3; joint++) FingerAngles[joint] = Mix(FingerAngles[joint], pose[7]);
        }
    }
}
