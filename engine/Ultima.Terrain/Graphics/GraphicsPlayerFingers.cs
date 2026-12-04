using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Curls the dressed avatar's fingers, as the Babylon.js game does (character-skin-preview.js, bindFingers): each
/// finger segment bends about an axis across its own length and the palm, by a rest curl plus the gait's finger
/// angle for its hand and segment; the first segment of each finger also turns toward the middle finger within the
/// palm. Everything is measured once, in the bind pose, from the joints' positions in actor space.
/// </summary>
internal sealed class GraphicsPlayerFingers
{
    private static readonly (string Digit, float[] Curls)[] Digits =
    [
        ("index", [.15f, .25f, .10f]), ("middle", [.19f, .29f, .13f]), ("ring", [.23f, .34f, .15f]),
        ("pinky", [.28f, .38f, .17f]), ("thumb", [.08f, .13f, .07f]),
    ];
    private readonly List<(Node Node, Vector3 Axis, Quaternion Bind, float Curl, int Channel, float Response)> _segments = [];

    /// <summary>Binds both hands while the skin is still in its bind pose; null when a finger joint is missing.</summary>
    internal static GraphicsPlayerFingers? Bind(Node actor, Node visual)
    {
        var fingers = new GraphicsPlayerFingers();
        for (var hand = 0; hand < 2; hand++)
        {
            var side = hand == 0 ? "_l" : "_r";
            Node? Joint(string name) => visual.Find(name + side);
            if (Joint("hand") is not { } wristNode || Joint("middle_01") is not { } middle1 || Joint("middle_02") is not { } middle2 ||
                Joint("index_01") is not { } index1 || Joint("pinky_01") is not { } pinky1) return null;
            Vector3 At(Node node) => Relative(node, actor).Translation;
            var wrist = At(wristNode);
            var palm = Vector3.Normalize(Vector3.Cross(At(index1) - At(pinky1), At(middle1) - wrist));
            // The palm faces the body: the left hand's inward side is +X in actor space, the right hand's -X.
            if (Vector3.Dot(palm, new Vector3(hand == 0 ? 1 : -1, 0, 0)) < 0) palm = -palm;
            Vector3 Planar(Vector3 direction) => Vector3.Normalize(direction - palm * Vector3.Dot(direction, palm));
            var forward = Planar(At(middle2) - At(middle1));
            foreach (var (digit, curls) in Digits)
            {
                var chain = new Node[3];
                for (var segment = 0; segment < 3; segment++)
                    if (Joint($"{digit}_0{segment + 1}") is { } node) chain[segment] = node; else return null;
                for (var segment = 0; segment < 3; segment++)
                {
                    var node = chain[segment];
                    var along = At(chain[Math.Min(segment + 1, 2)]) - At(chain[Math.Min(segment, 1)]);
                    if (!Matrix4x4.Invert(Relative(node, actor), out var inverse)) return null;
                    // The curl axis in the bone's own frame: across the segment and the palm.
                    var axis = Vector3.Normalize(Vector3.Cross(Vector3.TransformNormal(along, inverse), Vector3.TransformNormal(palm, inverse)));
                    var rest = node.Rotation;
                    if (segment == 0 && digit != "thumb")
                    {
                        // Bring the fingers toward the middle finger within the palm plane.
                        var direction = Planar(along);
                        var separation = MathF.Atan2(Vector3.Dot(palm, Vector3.Cross(direction, forward)), Vector3.Dot(direction, forward));
                        var localPalm = Vector3.Normalize(Vector3.TransformNormal(palm, inverse));
                        var handedness = inverse.GetDeterminant() < 0 ? -1 : 1;
                        rest *= Quaternion.CreateFromAxisAngle(localPalm, handedness * Math.Clamp(separation * .80f, -.28f, .28f));
                    }
                    fingers._segments.Add((node, axis, rest, curls[segment], hand * 3 + segment, digit == "thumb" ? .38f : 1));
                }
            }
        }
        return fingers;
    }

    /// <summary>Applies the gait's six finger angles: three segments of the left hand, then of the right.</summary>
    internal void Curl(ReadOnlySpan<double> angles)
    {
        foreach (var (node, axis, rest, curl, channel, response) in _segments)
            node.Rotation = rest * Quaternion.CreateFromAxisAngle(axis, curl + (float)angles[channel] * response);
    }

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
