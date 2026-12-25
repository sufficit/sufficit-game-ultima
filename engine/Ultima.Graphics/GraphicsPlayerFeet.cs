using System.Numerics;
using System.Runtime.Versioning;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Keeps the dressed avatar's feet on the gameplay rig's foot targets, as the Babylon.js game does after retargeting
/// (character-skin-preview.js, fitLegs): the engine solves each knee and ankle from the skin's own leg lengths
/// (PlayerSkinLegs) and the hip shift of the gait, each thigh and calf is aimed at its solved joint, and the foot
/// keeps the orientation the retargeting gave it.
/// </summary>
[SupportedOSPlatform("browser")]
internal sealed class GraphicsPlayerFeet
{
    private readonly PlayerSession _session;
    private readonly Node _actor, _visual;
    private readonly (Node Hip, Node Knee, Node Ankle, Node Driver, float Rise)[] _legs;
    private readonly double[] _input = new double[30];
    private readonly Matrix4x4[] _soles = new Matrix4x4[2];

    private GraphicsPlayerFeet(PlayerSession session, Node actor, Node visual, (Node, Node, Node, Node, float)[] legs) =>
        (_session, _actor, _visual, _legs) = (session, actor, visual, legs);

    /// <summary>Binds the legs while the skin is still in its bind pose; null when the skeleton lacks a leg joint.</summary>
    internal static GraphicsPlayerFeet? Bind(PlayerSession session, Node actor, Node visual, GraphicsCharacterRig rig, double floorOffset)
    {
        var legs = new (Node, Node, Node, Node, float)[2];
        for (var i = 0; i < 2; i++)
        {
            var side = i == 0 ? "_l" : "_r";
            if (visual.Find("thigh" + side) is not { } hip || visual.Find("calf" + side) is not { } knee ||
                visual.Find("foot" + side) is not { } ankle) return null;
            // The baked boot sole rests 20 mm below the upright reference floor, in the skin's own scale.
            // The skin stands floorOffset below the actor, but is still at the actor's origin when the legs are bound.
            var rise = Relative(ankle, actor).Translation.Y - (float)floorOffset - rig.AnkleRestHeight(i) + .020f * visual.Scale.Y;
            legs[i] = (hip, knee, ankle, rig.Ankle(i), rise);
        }
        return new(session, actor, visual, legs);
    }

    /// <summary>
    /// Aligns both legs. rootY is the actor's height, support the floor under it, weight the gait weight and yaw the
    /// actor's heading, all in engine terms; the visual is lifted by the engine's hip shift first.
    /// </summary>
    internal void Align(double rootY, double support, double weight, double delta, double yaw)
    {
        var soles = _soles;
        for (var i = 0; i < 2; i++)
        {
            var (hip, knee, ankle, driver, rise) = _legs[i];
            soles[i] = World(ankle);
            var target = World(driver).Translation + new Vector3(0, rise, 0);
            Write(World(hip).Translation, i * 15);
            Write(World(knee).Translation, i * 15 + 3);
            Write(soles[i].Translation, i * 15 + 6);
            Write(target, i * 15 + 9);
            (_input[i * 15 + 12], _input[i * 15 + 13], _input[i * 15 + 14]) = (Math.Sin(yaw), 0, Math.Cos(yaw));
        }
        var solved = _session.SolveSkinLegs(_input, rootY, support, weight, delta);
        _visual.Translation += new Vector3(0, (float)solved[12], 0);
        for (var i = 0; i < 2; i++)
        {
            var (hip, knee, ankle, _, _) = _legs[i];
            Aim(hip, knee, Read(solved, i * 6));
            Aim(knee, ankle, Read(solved, i * 6 + 3));
            Orient(ankle, soles[i]);
        }
    }

    // Engine coordinates are left-handed: the renderer's Z is mirrored on the way in and out.
    private void Write(Vector3 point, int at) => (_input[at], _input[at + 1], _input[at + 2]) = (point.X, point.Y, -point.Z);

    private static Vector3 Read(double[] values, int at) => new((float)values[at], (float)values[at + 1], (float)-values[at + 2]);

    // Turns the joint so its child lies toward the target, keeping the rest of its orientation.
    private void Aim(Node node, Node child, Vector3 target)
    {
        var world = World(node);
        var from = World(child).Translation - world.Translation;
        var to = target - world.Translation;
        if (from.LengthSquared() < 1e-10f || to.LengthSquared() < 1e-10f) return;
        Orient(node, world * Matrix4x4.CreateFromQuaternion(Between(Vector3.Normalize(from), Vector3.Normalize(to))));
    }

    // Gives the joint a world orientation through its parent's current transform; bind translation and scale stay.
    private void Orient(Node node, Matrix4x4 world)
    {
        if (!Matrix4x4.Invert(World(node.Parent), out var inverseParent)) return;
        if (Matrix4x4.Decompose(world * inverseParent, out _, out var rotation, out _)) node.Rotation = Quaternion.Normalize(rotation);
    }

    private static Quaternion Between(Vector3 from, Vector3 to)
    {
        var dot = Vector3.Dot(from, to);
        if (dot < -.9999f)
        {
            // Opposite directions: half a turn around any axis across them.
            var across = Vector3.Cross(Vector3.UnitX, from);
            if (across.LengthSquared() < 1e-6f) across = Vector3.Cross(Vector3.UnitY, from);
            return Quaternion.CreateFromAxisAngle(Vector3.Normalize(across), MathF.PI);
        }
        var axis = Vector3.Cross(from, to);
        return Quaternion.Normalize(new Quaternion(axis.X, axis.Y, axis.Z, 1 + dot));
    }

    private Matrix4x4 World(Node? node) => Relative(node, _actor) * _actor.LocalMatrix;

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
