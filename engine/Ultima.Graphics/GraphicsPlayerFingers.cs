using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Curls the dressed avatar's fingers, as the Babylon.js game does (character-skin-preview.js, bindFingers). The engine
/// decides the axes and angles (PlayerFingerCurl); this class finds the joints, measures them once in the bind pose, in
/// actor space, and turns them.
/// </summary>
internal sealed class GraphicsPlayerFingers
{
    private readonly List<(Node Node, Vector3 Axis, Quaternion Bind, int Hand, int Digit, int Segment)> _segments = [];

    /// <summary>Binds both hands while the skin is still in its bind pose; null when a finger joint is missing.</summary>
    internal static GraphicsPlayerFingers? Bind(Node actor, Node visual)
    {
        var fingers = new GraphicsPlayerFingers();
        for (var hand = 0; hand < 2; hand++)
        {
            var side = hand == 0 ? "_l" : "_r";
            Node? Joint(string name) => visual.Find(name + side);
            if (Joint("hand") is not { } wrist || Joint("middle_01") is not { } middle1 || Joint("middle_02") is not { } middle2 ||
                Joint("index_01") is not { } index1 || Joint("pinky_01") is not { } pinky1) return null;
            Vector3 At(Node node) => Relative(node, actor).Translation;
            var palm = PlayerFingerCurl.Palm(hand, At(wrist), At(index1), At(middle1), At(pinky1));
            var forward = PlayerFingerCurl.Planar(At(middle2) - At(middle1), palm);
            for (var digit = 0; digit < PlayerFingerCurl.Digits.Length; digit++)
            {
                var chain = new Node[PlayerFingerCurl.Segments];
                for (var segment = 0; segment < chain.Length; segment++)
                    if (Joint($"{PlayerFingerCurl.Digits[digit]}_0{segment + 1}") is { } node) chain[segment] = node; else return null;
                for (var segment = 0; segment < chain.Length; segment++)
                {
                    var node = chain[segment];
                    // The last segment has no joint after it and keeps the direction of the one before.
                    var along = At(chain[Math.Min(segment + 1, 2)]) - At(chain[Math.Min(segment, 1)]);
                    if (!Matrix4x4.Invert(Relative(node, actor), out var inverse)) return null;
                    var (axis, turn) = PlayerFingerCurl.Segment(digit, segment, along, palm, forward, inverse);
                    fingers._segments.Add((node, axis, node.Rotation * turn, hand, digit, segment));
                }
            }
        }
        return fingers;
    }

    /// <summary>Applies the gait's six finger angles: three segments of the left hand, then of the right.</summary>
    internal void Curl(ReadOnlySpan<double> angles)
    {
        foreach (var (node, axis, rest, hand, digit, segment) in _segments)
            node.Rotation = rest * Quaternion.CreateFromAxisAngle(axis,
                PlayerFingerCurl.Bend(digit, segment, angles[hand * PlayerFingerCurl.Segments + segment]));
    }

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
