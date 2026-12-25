using System.Numerics;
using Sufficit.Graphics;
using Ultima.Models.Core;
using M = Ultima.Terrain.Graphics.GraphicsCharacterModel;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCharacterRig
{
    // The rig of a body with an anatomy packet (the player): the engine's ordered model-space pivots (PlayerAnatomy)
    // and the body's own measurements for the limbs, with a hip roll joint above each hip so the leg takes the
    // engine's solved rotations (PlayerLegRotations), as the Babylon.js rig does.
    private readonly Node?[] _hipRolls = new Node?[2];
    private readonly double[] _legInput = new double[16];
    private readonly double[] _legRotations = new double[2 * PlayerLegRotations.OutputStride];
    private readonly double _femur, _tibia;

    internal GraphicsCharacterRig(string name, GraphicsCharacterModel model, HumanoidBody body, AnatomyJoint[] anatomy)
    {
        Root = new Node(name);
        _pivots[Root] = Vector3.Zero;
        _limbs = true;
        (_femur, _tibia) = (body.FemurLength, body.TibiaLength);
        var joints = new Dictionary<string, Node>(StringComparer.Ordinal) { ["root"] = Root };
        foreach (var joint in anatomy)
        {
            var parent = joints[joint.Parent];
            if (joint.Name.StartsWith("hip-", StringComparison.Ordinal))
            {
                parent = Joint(joint.Name + "-roll", parent, joint.X, joint.Y, joint.Z);
                _hipRolls[joint.Name.EndsWith("left", StringComparison.Ordinal) ? 0 : 1] = parent;
            }
            joints[joint.Name] = Joint(joint.Name, parent, joint.X, joint.Y, joint.Z);
        }
        (_upper, _head, _eyes) = (joints["upper-body"], joints["head-pivot"], joints["eye-pivot"]);
        KeepSkinJoints(joints);
        var head = (float)(body.Height * .07);
        Mesh thigh = M.Limb("thigh", _femur, _femur + .085, body.ThighRadius, model.Materials.GetValueOrDefault("legs"));
        Mesh shin = M.Limb("shin", _tibia, _tibia + .085, body.CalfRadius, model.Materials.GetValueOrDefault("legs"));
        Mesh shoe = M.ShoeMesh(body.LegRadius, model.Materials.GetValueOrDefault("shoes"));
        for (var i = 0; i < 2; i++)
        {
            var side = i * 2 - 1;
            var suffix = i == 0 ? "left" : "right";
            _brows[i] = Hang(_head, "brow", model.Brow, new(side * head * .36f * (float)body.FaceWidth, head * 1.34f, head * .9f));
            (_shoulders[i], _elbows[i]) = (joints["shoulder-" + suffix], joints["elbow-" + suffix]);
            var wrist = joints["wrist-" + suffix];
            // Each arm segment hangs straight from its joint, as long as the drop to the next joint.
            double upper = _pivots[_shoulders[i]].Y - _pivots[_elbows[i]].Y, fore = _pivots[_elbows[i]].Y - _pivots[wrist].Y;
            var shirt = model.Materials.GetValueOrDefault("arm-" + suffix);
            Hang(_shoulders[i], "upper-arm", M.Limb("upper-arm", upper, upper + body.UpperArmRadius, body.UpperArmRadius, shirt), Vector3.Zero);
            Hang(_elbows[i], "forearm", M.Limb("forearm", fore, fore + body.ForearmRadius, body.ForearmRadius, shirt), Vector3.Zero);
            if (model.Groups.TryGetValue("hand-" + suffix, out var hand)) Hang(wrist, "hand", hand, -_pivots[wrist]);
            (_hips[i], _knees[i], _ankles[i]) = (joints["hip-" + suffix], joints["knee-" + suffix], joints["ankle-" + suffix]);
            Hang(_hips[i], "thigh", thigh, Vector3.Zero);
            Hang(_knees[i], "shin", shin, Vector3.Zero);
            _shoes[i] = Hang(_ankles[i], "shoe", shoe, new(0, 0, (float)body.ShoeOffset));
        }
        _mouth = Hang(_head, "mouth", model.Mouth, new(0, head * .68f, head * .96f));
        HangGroups(model);
        Upper(0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0);
    }

    /// <summary>Whether this body follows an anatomy packet and takes solved leg rotations.</summary>
    internal bool HasAnatomy => _hipRolls[0] is not null;

    /// <summary>
    /// Poses the legs from the player's character frame: the pitches start at <paramref name="start"/> + 1 and the
    /// rolls, yaws and swivels are at the frame's fixed places; the engine turns them into hip and ankle rotations.
    /// </summary>
    internal void SolveLegs(double[] frame, int start)
    {
        for (var leg = 0; leg < 2; leg++)
        {
            // Written in place: this runs every frame for each body and must not allocate.
            int pitch = start + 1 + leg * 3, o = leg * 8;
            (_legInput[o], _legInput[o + 1], _legInput[o + 2]) = (frame[pitch], frame[pitch + 1], frame[pitch + 2]);
            (_legInput[o + 3], _legInput[o + 4], _legInput[o + 5]) = (frame[37 + leg], frame[39 + leg], frame[43 + leg]);
            (_legInput[o + 6], _legInput[o + 7]) = (_femur, _tibia);
        }
        var rotations = _legRotations;
        PlayerLegRotations.Write(_legInput, rotations, 2);
        for (var leg = 0; leg < 2; leg++)
        {
            var o = leg * 8;
            _knees[leg].Rotation = Euler(frame[start + 2 + leg * 3], 0, 0);
            (_pitches[3 + leg * 4], _pitches[4 + leg * 4]) = (Pitch(rotations[o], rotations[o + 1], rotations[o + 2], rotations[o + 3]), frame[start + 2 + leg * 3]);
            _hipRolls[leg]!.Rotation = Euler(0, 0, frame[37 + leg]);
            _hips[leg].Rotation = Mirror(rotations[o], rotations[o + 1], rotations[o + 2], rotations[o + 3]);
            _ankles[leg].Rotation = Mirror(rotations[o + 4], rotations[o + 5], rotations[o + 6], rotations[o + 7]);
        }
    }

    // An engine-space quaternion mirrored on Z for the renderer.
    private static Quaternion Mirror(double x, double y, double z, double w) => new((float)-x, (float)-y, (float)z, (float)w);
}
