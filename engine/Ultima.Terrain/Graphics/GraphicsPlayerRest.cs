using System.Numerics;
using System.Runtime.Versioning;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Lays the dressed avatar on its back on the floor, as the Babylon.js game does (character-rest-pose.js): the
/// engine (PlayerRestFit) reads the joints' world positions and returns world-space turns for the spine, neck,
/// head and hands and an offset for the whole body, so the back rests on the ground and the head lies face up.
/// The engine works in its left-handed world; positions and turns are mirrored on Z on the way in and out.
/// </summary>
[SupportedOSPlatform("browser")]
internal sealed class GraphicsPlayerRest
{
    private readonly Node _actor, _visual, _head, _neck;
    private readonly Node[] _nodes, _segments, _hands;
    private readonly Quaternion _neckRest;
    private readonly double[] _input = new double[PlayerRestFit.InputLength];
    private readonly double[] _output = new double[PlayerRestFit.OutputLength];

    private GraphicsPlayerRest(Node actor, Node visual, Node[] nodes, Node[] segments, Node head, Node neck, Node[] hands) =>
        (_actor, _visual, _nodes, _segments, _head, _neck, _hands, _neckRest) = (actor, visual, nodes, segments, head, neck, hands, neck.Rotation);

    /// <summary>Binds the fit's joints; null when the skeleton lacks one.</summary>
    internal static GraphicsPlayerRest? Bind(Node actor, Node visual)
    {
        var nodes = new Node[PlayerRestFit.Joints.Length];
        for (var i = 0; i < nodes.Length; i++)
            if (visual.Find(PlayerRestFit.Joints[i]) is { } node) nodes[i] = node; else return null;
        if (visual.Find("head") is not { } head || visual.Find("neck_01") is not { } neck ||
            visual.Find("hand_l") is not { } left || visual.Find("hand_r") is not { } right) return null;
        return new(actor, visual, nodes, Array.ConvertAll(PlayerRestFit.SegmentNodes, index => nodes[index]), head, neck, [left, right]);
    }

    /// <summary>The neck is not retargeted: it returns to its rest before each frame's fit.</summary>
    internal void Reset() => _neck.Rotation = _neckRest;

    /// <summary>Fits the lying body; weight is the lying weight, support the floor height, yaw the fall yaw.</summary>
    internal void Apply(double weight, double support, double yaw, double actorYaw)
    {
        if (weight <= .001) return;
        for (var i = 0; i < _nodes.Length; i++)
        {
            var point = World(_nodes[i]).Translation;
            (_input[i * 3], _input[i * 3 + 1], _input[i * 3 + 2]) = (point.X, point.Y, -point.Z);
        }
        var extras = _nodes.Length * 3;
        var actor = _actor.Translation;
        (_input[extras], _input[extras + 1], _input[extras + 2], _input[extras + 3], _input[extras + 4]) = (yaw + actorYaw, weight, actor.X, actor.Y, -actor.Z);
        (_input[extras + 5], _input[extras + 6], _input[extras + 7]) = (actorYaw, support, _visual.Scale.Y);
        var output = _output;
        PlayerRestFit.Solve(_input, output);
        // The head keeps its face-up world orientation while the neck below it bends.
        var head = World(_head);
        var offset = 0;
        foreach (var node in _segments) Turn(node, output, ref offset);
        SetWorldRotation(_head, head);
        Turn(_head, output, ref offset);
        foreach (var hand in _hands) Turn(hand, output, ref offset);
        _visual.Translation += new Vector3((float)output[offset], (float)output[offset + 1], (float)-output[offset + 2]);
    }

    // Applies one world-space turn from the engine, mirrored on Z, after the node's current world transform.
    private void Turn(Node node, double[] output, ref int offset)
    {
        var turn = new Quaternion((float)-output[offset], (float)-output[offset + 1], (float)output[offset + 2], (float)output[offset + 3]);
        offset += 4;
        SetWorldRotation(node, World(node) * Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(turn)));
    }

    private void SetWorldRotation(Node node, Matrix4x4 world)
    {
        if (Matrix4x4.Invert(World(node.Parent), out var inverseParent) && Matrix4x4.Decompose(world * inverseParent, out _, out var rotation, out _))
            node.Rotation = Quaternion.Normalize(rotation);
    }

    private Matrix4x4 World(Node? node) => Relative(node, _actor) * _actor.LocalMatrix;

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
