using System.Numerics;
using System.Runtime.Versioning;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The authored poses of the dressed avatar (dance, gestures, crouched idle, actions, getting up), as the Babylon.js
/// game blends them (character-skin-preview.js): the engine composes each joint's bind rotation with the clip
/// (PlayerAuthoredLayers) and the retargeted actor-space rotation turns toward it by the pose, arm or leg weight.
/// </summary>
[SupportedOSPlatform("browser")]
internal sealed class GraphicsPlayerPoses
{
    private static readonly string[] Legs = ["thigh_l", "calf_l", "foot_l", "thigh_r", "calf_r", "foot_r"];
    private static readonly Quaternion HalfTurnX = Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI);
    private readonly Dictionary<string, int> _joints = new(StringComparer.OrdinalIgnoreCase);
    private readonly PlayerSession _session;
    private readonly double[] _placement = new double[5];
    private double[] _frame = [];

    /// <summary>Hands the skin's bind rotations to the engine while the skeleton is still in its bind pose.</summary>
    internal GraphicsPlayerPoses(PlayerSession session, GraphicsCastSkin skin)
    {
        _session = session;
        (Posing, PosingLeg) = (Pose, PoseLeg);
        var names = PlayerAuthoredPoses.Joints;
        var bind = new double[names.Length * 4];
        Array.Fill(bind, double.NaN);
        for (var i = 0; i < names.Length; i++)
        {
            if (skin.ActorRotation(names[i]) is not { } rotation) continue;
            _joints[names[i]] = i;
            var engine = Convert(rotation);
            (bind[i * 4], bind[i * 4 + 1], bind[i * 4 + 2], bind[i * 4 + 3]) = (engine.X, engine.Y, engine.Z, engine.W);
        }
        session.AuthoredLayers.SetBind(bind);
    }

    /// <summary>Pose weight of the frame: above zero an authored pose shows.</summary>
    internal double Weight => _frame.Length > 0 ? _frame[0] : 0;

    /// <summary>Leg weight of the frame: above zero the clip also poses the legs, after the ground solve.</summary>
    internal double LegWeight => _frame.Length > 2 ? _frame[2] : 0;

    /// <summary>Advances the engine's authored layers; actionProgress is 0 to 1, or -1 without an action.</summary>
    internal void Advance(double delta, double actionProgress) => _frame = _session.AdvanceAuthoredPose(delta, actionProgress);

    /// <summary>(pose weight, pelvis weight, pelvis x, y, z) for the engine's skin placement.</summary>
    internal double[] Placement()
    {
        if (_frame.Length > 0)
            (_placement[0], _placement[1], _placement[2], _placement[3], _placement[4]) = (_frame[0], _frame[1], _frame[^3], _frame[^2], _frame[^1]);
        return _placement;
    }

    /// <summary>Turns a retargeted joint toward its authored rotation; legs wait for <see cref="PoseLeg"/>.</summary>
    internal Quaternion Pose(string bone, Quaternion rotation)
    {
        if (!_joints.TryGetValue(bone, out var joint) || Array.IndexOf(Legs, bone) >= 0) return rotation;
        var arm = bone.StartsWith("clavicle_", StringComparison.Ordinal) || bone.StartsWith("upperarm_", StringComparison.Ordinal) ||
            bone.StartsWith("lowerarm_", StringComparison.Ordinal) || bone.StartsWith("hand_", StringComparison.Ordinal);
        return Blend(joint, rotation, arm ? _frame[3] : _frame[0]);
    }

    /// <summary>Turns a leg joint toward its authored rotation by the leg weight.</summary>
    internal Quaternion PoseLeg(string bone, Quaternion rotation) =>
        _joints.TryGetValue(bone, out var joint) ? Blend(joint, rotation, _frame[2]) : rotation;

    internal static ReadOnlySpan<string> LegBones => Legs;

    /// <summary><see cref="Pose"/> and <see cref="PoseLeg"/> as delegates kept for the frame loop.</summary>
    internal Func<string, Quaternion, Quaternion> Posing { get; }
    internal Func<string, Quaternion, Quaternion> PosingLeg { get; }

    private Quaternion Blend(int joint, Quaternion rotation, double weight)
    {
        if (weight <= 0) return rotation;
        var o = PlayerAuthoredLayers.Header + joint * 4;
        var target = new Quaternion((float)_frame[o], (float)_frame[o + 1], (float)_frame[o + 2], (float)_frame[o + 3]);
        return Convert(Quaternion.Slerp(Convert(rotation), target, (float)Math.Min(1, weight)));
    }

    // Between this renderer's actor-space rotation and the one the authored clips use. Babylon.js keeps the glTF
    // skeleton mirrored on Z and decomposes a mirrored matrix with a negative Y scale, so its rotation is this one
    // mirrored on Z after a half turn about X; the same step converts back.
    internal static Quaternion Convert(Quaternion rotation) =>
        Quaternion.Normalize(Quaternion.Concatenate(HalfTurnX, new(-rotation.X, -rotation.Y, rotation.Z, rotation.W)));
}
