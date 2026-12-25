using System.Numerics;
using System.Runtime.Versioning;
using Sufficit.Graphics;
using M = Ultima.Terrain.Graphics.GraphicsCharacterModel;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// One character's joints, the port of the Babylon.js rig (character-rig.js) for a body without an anatomy packet:
/// upper body, head, eyes, shoulders, elbows, wrists, hips, knees and ankles, with each descriptor group hanging from
/// its joint. Joint positions and angles are the engine's (left-handed, z forward); they are mirrored for the renderer.
/// </summary>
[SupportedOSPlatform("browser")]
internal sealed partial class GraphicsCharacterRig
{
    private readonly Dictionary<Node, Vector3> _pivots = [];
    private readonly Node _upper, _head, _eyes, _mouth;
    private readonly Node[] _brows = new Node[2], _shoulders = new Node[2], _elbows = new Node[2];
    private readonly Node[] _hips = new Node[2], _knees = new Node[2], _ankles = new Node[2];
    private readonly bool _limbs;

    internal GraphicsCharacterRig(string name, GraphicsCharacterModel model)
    {
        Root = new Node(name);
        _pivots[Root] = Vector3.Zero;
        _limbs = !model.Guardian;
        var head = (float)(model.Guardian ? 1.7 * .075 : M.Height * .07);
        var headBase = (float)(model.Guardian ? 1.7 * .82 : M.Height - 2 * head);
        _upper = Joint("upper-body", Root, 0, model.Guardian ? 1.7 * .52 : M.HipHeight);
        _head = Joint("head-pivot", _upper, 0, headBase);
        _eyes = Joint("eye-pivot", _head, 0, headBase + 1.1 * head);
        if (model.Guardian)
        {
            foreach (var side in new[] { -1, 1 }) Hang(_eyes, "eye", model.Eye, new(side * head * .36f, 0, head * .94f));
        }
        for (var i = 0; i < 2; i++)
        {
            var side = i * 2 - 1;
            _brows[i] = Hang(_head, "brow", model.Brow, new(side * head * .36f, head * 1.34f, head * .9f));
            if (!_limbs) continue;
            var suffix = i == 0 ? "left" : "right";
            _shoulders[i] = Joint("shoulder-" + suffix, _upper, side * M.ArmOffset, M.Height * M.ShoulderRatio);
            _elbows[i] = Joint("elbow-" + suffix, _shoulders[i], side * M.ArmOffset, M.Height * (M.ShoulderRatio - .17));
            var wrist = Joint("wrist-" + suffix, _elbows[i], side * M.ArmOffset, M.Height * (M.ShoulderRatio - .35));
            Hang(_shoulders[i], "upper-arm", model.UpperArmMesh, Vector3.Zero);
            Hang(_elbows[i], "forearm", model.ForearmMesh, Vector3.Zero);
            if (model.Groups.TryGetValue("hand-" + suffix, out var hand)) Hang(wrist, "hand", hand, -_pivots[wrist]);
            _hips[i] = Joint("hip-" + suffix, Root, side * M.LegSpacing, M.HipHeight);
            _knees[i] = Joint("knee-" + suffix, _hips[i], side * M.LegSpacing, M.HipHeight - M.LegSegment);
            _ankles[i] = Joint("ankle-" + suffix, _knees[i], side * M.LegSpacing, M.HipHeight - 2 * M.LegSegment);
            Hang(_hips[i], "thigh", model.Leg, Vector3.Zero);
            Hang(_knees[i], "shin", model.Leg, Vector3.Zero);
            _shoes[i] = Hang(_ankles[i], "shoe", model.Shoe, new(0, 0, (float)M.ShoeOffset));
        }
        _mouth = Hang(_head, "mouth", model.Mouth, new(0, head * .68f, head * .96f));
        HangGroups(model);
        Upper(0, 0, 0, 0, 0, 1, 1, 1, 0, 0, 0);
    }

    internal Node Root { get; }

    private static int _serials;
    private readonly Node?[] _shoes = new Node?[2];

    /// <summary>Tells this body's shoes apart from the others' in the engine's footstep rules.</summary>
    internal int Serial { get; } = ++_serials;

    /// <summary>The shoe of a side (0 left, 1 right), or null for a body without legs.</summary>
    internal Node? Shoe(int side) => _shoes[side];

    /// <summary>Half sizes of the shoe ellipsoid, in metres.</summary>
    internal Vector3 ShoeHalf => _shoeHalf ??= _shoes[0]?.Mesh is { } mesh && mesh.Primitives[0].Bounds is var box ? (box.Max - box.Min) / 2 : Vector3.Zero;

    private Vector3? _shoeHalf;

    // Every descriptor group hangs from its joint, in model space while the joints rest.
    private void HangGroups(GraphicsCharacterModel model)
    {
        foreach (var (group, mesh) in model.Groups)
        {
            var pivot = group switch
            {
                "torso" or "shoulders" or "tunic" or "neck" => _upper,
                "head" or "ears" or "hair" or "hood" or "skin" => _head,
                "eyes" => _eyes,
                // The articulated limbs above replace these static groups; hands already hang from the wrists.
                "legs" or "shoes" or "arm-left" or "arm-right" or "hand-left" or "hand-right" when _limbs => null,
                _ => Root,
            };
            if (pivot is not null) Hang(pivot, group, mesh, -_pivots[pivot]);
        }
    }

    /// <summary>Gait phase and weight, idle clock and speech level the engine carries between frames.</summary>
    internal double Phase { get; set; }

    internal double Weight { get; set; }

    internal double Clock { get; set; }

    internal double Speech { get; set; }

    /// <summary>Hip, knee and ankle pitches of the left and the right leg.</summary>
    internal void Legs(ReadOnlySpan<double> angles)
    {
        if (!_limbs || HasAnatomy) return;
        for (var i = 0; i < 2; i++)
        {
            _hips[i].Rotation = Euler(angles[i * 3], 0, 0);
            _knees[i].Rotation = Euler(angles[i * 3 + 1], 0, 0);
            _ankles[i].Rotation = Euler(angles[i * 3 + 2], 0, 0);
        }
    }

    /// <summary>Torso and head lean, blink, mouth, brows and arm swing, as the engine's character frame gives them.</summary>
    internal void Upper(double torsoX, double torsoY, double torsoZ, double headX, double headZ, double blink,
        double mouthX, double mouthY, double brow, double leftArm, double rightArm)
    {
        _upper.Rotation = Euler(torsoX, torsoY, torsoZ);
        (_headX, _headZ) = (headX, headZ);
        (_pitches[0], _torsoY, _torsoZ, _pitches[1], _pitches[5]) = (torsoX, torsoY, torsoZ, leftArm, rightArm);
        (_pitches[2], _pitches[6]) = (0, 0);
        _head.Rotation = Euler(headX, 0, headZ);
        _eyes.Scale = new(1, (float)blink, 1);
        _mouth.Scale = new((float)mouthX, (float)mouthY, 1);
        _brows[0].Rotation = Euler(0, 0, brow);
        _brows[1].Rotation = Euler(0, 0, -brow);
        if (!_limbs) return;
        // The arms rest slightly open, as the rig sets them.
        _shoulders[0].Rotation = Euler(leftArm, 0, -.055);
        _shoulders[1].Rotation = Euler(rightArm, 0, .055);
    }

    // A joint at a model-space point (engine coordinates), stored relative to its parent.
    private Node Joint(string name, Node parent, double x, double y, double z = 0)
    {
        var point = new Vector3((float)x, (float)y, (float)z);
        var node = parent.AddChild(new Node(Root.Name + "-" + name) { Translation = Flip(point - _pivots[parent]) });
        _pivots[node] = point;
        return node;
    }

    private Node Hang(Node pivot, string name, Mesh? mesh, Vector3 offset) =>
        pivot.AddChild(new Node(Root.Name + "-" + name) { Mesh = mesh, Translation = Flip(offset) });

    private static Vector3 Flip(Vector3 engine) => engine with { Z = -engine.Z };

    // Babylon.js Euler angles (yaw, then pitch, then roll) in engine space, mirrored on Z for the renderer.
    private static Quaternion Euler(double x, double y, double z)
    {
        var q = Quaternion.CreateFromYawPitchRoll((float)y, (float)x, (float)z);
        return new(-q.X, -q.Y, q.Z, q.W);
    }
}
