using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    // What the dressed avatar adds to the player's rig, as the Babylon.js rig applies the skinned gait: a pelvis that
    // twists and rolls, the chest sharing that twist, clavicles, bent elbows and wrists, and a sideways sway.
    private Node? _chest, _pelvis;
    private readonly Node?[] _clavicles = new Node?[2], _wrists = new Node?[2];
    private readonly double[] _wristPitches = new double[2];
    private double _headX, _headZ;

    /// <summary>The gait's finger angles: three segments of the left hand, then of the right.</summary>
    internal double[] FingerAngles { get; } = new double[6];

    /// <summary>Sideways sway of the whole avatar, in metres.</summary>
    internal double SkinSway { get; private set; }

    /// <summary>
    /// The skinned gait from the player's character frame, starting at <paramref name="index"/>: pelvis yaw, roll and
    /// sway, chest yaw and roll, head yaw, clavicle yaw and roll, then the elbow and the wrist pitch of each side.
    /// </summary>
    internal void SkinGait(double[] frame, int index)
    {
        if (_chest is null || _pelvis is null) return;
        _pelvis.Rotation = Euler(0, frame[index], frame[index + 1]);
        SkinSway = frame[index + 2];
        // The engine already shares the pelvis twist between the lower spine and the chest.
        _chest.Rotation = Euler(0, frame[index + 3], frame[index + 4]);
        _head.Rotation = Euler(_headX, frame[index + 5], _headZ);
        for (var joint = 0; joint < 6; joint++) FingerAngles[joint] = frame[index + 12 + joint];
        for (var side = 0; side < 2; side++)
        {
            if (_clavicles[side] is { } clavicle) clavicle.Rotation = Euler(0, frame[index + 6], frame[index + 7]);
            _elbows[side].Rotation = Euler(frame[index + 8 + side], 0, 0);
            _pitches[2 + side * 4] = frame[index + 8 + side];
            _wristPitches[side] = frame[index + 10 + side];
            if (_wrists[side] is { } wrist) wrist.Rotation = Euler(frame[index + 10 + side], 0, 0);
        }
    }

    // Pitches last applied, which the posture blend starts from: torso, then shoulder, elbow, hip and knee per side.
    private readonly double[] _pitches = new double[9];
    private readonly double[] _blended = new double[PlayerPostureBlend.OutputSize];
    private double _torsoY, _torsoZ;

    /// <summary>
    /// Blends the engine's posture frame (PlayerPosture: crouch, prone, sit and the rest) into the current torso,
    /// shoulder, elbow, hip and knee pitches, as the Babylon.js rig does (PlayerPostureBlend).
    /// </summary>
    internal void Posture(double[] pose)
    {
        if (!HasAnatomy) return;
        var result = _blended;
        PlayerPostureBlend.Apply(pose, _pitches, result);
        _upper.Rotation = Euler(result[0], _torsoY, _torsoZ);
        // The carrying pose blends from these.
        _pitches[0] = result[0];
        var legs = result[9] > 0;
        for (var side = 0; side < 2; side++)
        {
            var j = 1 + side * 4;
            _shoulders[side].Rotation = Euler(result[j], 0, side == 0 ? -.055 : .055);
            _elbows[side].Rotation = Euler(result[j + 1], 0, 0);
            (_pitches[j], _pitches[j + 1]) = (result[j], result[j + 1]);
            if (!legs) continue;
            _hips[side].Rotation = Euler(result[j + 2], 0, 0);
            _knees[side].Rotation = Euler(result[j + 3], 0, 0);
        }
    }

    // The pitch of an engine-space rotation, as Babylon.js reads it from a quaternion.
    private static double Pitch(double x, double y, double z, double w)
    {
        var axis = y * z - x * w;
        return axis < -.4999999 ? Math.PI / 2 : axis > .4999999 ? -Math.PI / 2 : Math.Asin(-2 * axis);
    }

    /// <summary>The gameplay ankle joint of a side (0 left, 1 right): the dressed avatar's foot target.</summary>
    internal Node Ankle(int side) => _ankles[side];

    /// <summary>The ankle joint's height above the feet in the rest pose.</summary>
    internal float AnkleRestHeight(int side) => _pivots[_ankles[side]].Y;

    /// <summary>The cast's drivers plus the joints only the player's anatomy rig has, for the dressed avatar.</summary>
    internal IEnumerable<(string Bone, Node Driver, Matrix4x4 Neutral, Matrix4x4 Correction)> SkinDrivers()
    {
        foreach (var driver in CastDrivers()) yield return driver;
        if (_chest is null || _pelvis is null) yield break;
        yield return ("pelvis", _pelvis, Matrix4x4.Identity, Matrix4x4.Identity);
        yield return ("spine_03", _chest, Matrix4x4.Identity, Matrix4x4.Identity);
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? "_l" : "_r";
            var sign = i == 0 ? 1 : -1;
            if (_clavicles[i] is { } clavicle) yield return ("clavicle" + side, clavicle, Matrix4x4.Identity, Matrix4x4.Identity);
            if (_wrists[i] is not { } wrist) continue;
            // The hand keeps the forearm's lowered and slightly bent rest, as the forearm driver does.
            var shoulders = Matrix4x4.CreateFromQuaternion(Euler(0, 0, -.055 * sign));
            var rest = Matrix4x4.CreateRotationZ(.575f * sign) * Matrix4x4.CreateFromQuaternion(Euler(.59, 0, 0));
            yield return ("hand" + side, wrist, shoulders, rest);
        }
    }

    // The anatomy rig's own chest, clavicles and wrists, and a pelvis joint that carries only the gait's twist.
    private void KeepSkinJoints(Dictionary<string, Node> joints)
    {
        _chest = joints.GetValueOrDefault("chest");
        _pelvis = Root.AddChild(new Node(Root.Name + "-pelvis"));
        (_clavicles[0], _clavicles[1]) = (joints.GetValueOrDefault("clavicle-left"), joints.GetValueOrDefault("clavicle-right"));
        (_wrists[0], _wrists[1]) = (joints.GetValueOrDefault("wrist-left"), joints.GetValueOrDefault("wrist-right"));
    }
}
