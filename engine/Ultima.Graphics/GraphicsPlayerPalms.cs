using System.Numerics;
using System.Runtime.Versioning;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Rests the drawn palms on two points of a load: the body leans when the arms are too short, then each arm bends to
/// its point. Bones come from the avatar when it has them and from the rig otherwise. Reserves no memory per frame.
/// </summary>
[SupportedOSPlatform("browser")]
internal sealed class GraphicsPlayerPalms
{
    // Shoulder, elbow, palm, goal and elbow pole of each arm, in engine space.
    private readonly double[] _arms = new double[30];

    /// <summary>Call after the body took its pose. The goals are in renderer space.</summary>
    internal void Rest(PlayerSession player, GraphicsCharacterRig rig, GraphicsPlayerArmBones? bones, Vector3 left, Vector3 right, double yaw)
    {
        var (sin, cos) = Math.SinCos(yaw);
        ReadArms(rig, bones);
        for (var side = 0; side < 2; side++)
        {
            Write(_arms, side * 15 + 9, side == 0 ? left : right);
            // Elbows point down and outwards.
            var sign = side == 0 ? -1 : 1;
            (_arms[side * 15 + 12], _arms[side * 15 + 13], _arms[side * 15 + 14]) = (sign * cos, -.2, -sign * sin);
        }
        var spine = bones?.Spine ?? rig.UpperBody;
        var pivot = spine.WorldMatrix.Translation;
        var bend = WorldPalmContact.Brace(_arms, Mirror(pivot), (float)yaw);
        if (bend > 0)
        {
            var (lean, rise) = Math.SinCos(bend);
            Aim(spine, pivot + Vector3.UnitY, pivot + Mirror(new((float)(sin * lean), (float)rise, (float)(cos * lean))));
            ReadArms(rig, bones);
        }
        var solved = player.SolvePalms(_arms);
        for (var side = 0; side < 2; side++)
        {
            var forearm = Forearm(rig, bones, side);
            Aim(UpperArm(rig, bones, side), forearm.WorldMatrix.Translation, Read(solved, side * 6));
            Aim(forearm, Palm(rig, bones, side), Read(solved, side * 6 + 3));
        }
    }

    internal static Node UpperArm(GraphicsCharacterRig rig, GraphicsPlayerArmBones? bones, int side) =>
        bones?.UpperArm(side) ?? rig.Shoulder(side);

    internal static Vector3 Palm(GraphicsCharacterRig rig, GraphicsPlayerArmBones? bones, int side) =>
        bones?.Palm(side) ?? rig.Palm(side);

    /// <summary>Stores a renderer point in engine space, which mirrors Z.</summary>
    internal static void Write(double[] values, int at, Vector3 point) =>
        (values[at], values[at + 1], values[at + 2]) = (point.X, point.Y, -point.Z);

    /// <summary>Reads an engine point into renderer space.</summary>
    internal static Vector3 Read(double[] values, int at) => new((float)values[at], (float)values[at + 1], (float)-values[at + 2]);

    private static Node Forearm(GraphicsCharacterRig rig, GraphicsPlayerArmBones? bones, int side) =>
        bones?.Forearm(side) ?? rig.Elbow(side);

    internal static Vector3 Mirror(Vector3 point) => point with { Z = -point.Z };

    private void ReadArms(GraphicsCharacterRig rig, GraphicsPlayerArmBones? bones)
    {
        for (var side = 0; side < 2; side++)
        {
            Write(_arms, side * 15, UpperArm(rig, bones, side).WorldMatrix.Translation);
            Write(_arms, side * 15 + 3, Forearm(rig, bones, side).WorldMatrix.Translation);
            Write(_arms, side * 15 + 6, Palm(rig, bones, side));
        }
    }

    // Turns a joint so the point it carries lies towards the goal. Working in joint space keeps mirrored bones right.
    private static void Aim(Node joint, Vector3 endpoint, Vector3 goal)
    {
        if (!Matrix4x4.Invert(joint.WorldMatrix, out var inverse)) return;
        Vector3 from = Vector3.Transform(endpoint, inverse), to = Vector3.Transform(goal, inverse);
        if (from.LengthSquared() < 1e-10f || to.LengthSquared() < 1e-10f) return;
        (from, to) = (Vector3.Normalize(from), Vector3.Normalize(to));
        var w = 1 + Vector3.Dot(from, to);
        // Opposite directions have no single shortest turn; the pose stays for this frame.
        if (w < 1e-6f) return;
        var turn = Quaternion.Normalize(new Quaternion(Vector3.Cross(from, to), w));
        joint.Rotation = Quaternion.Normalize(Quaternion.Concatenate(turn, joint.Rotation));
    }
}
