using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The palms resting on a dragged object, the port of game-palm-contact.js: the engine (WorldPalmContact) finds the
    // surface points, the forward brace and the arm angles; the drawn bones are aimed at its answers.
    private readonly double[] _palmArms = new double[30];

    // Engine space mirrors the renderer's Z.
    private static Vector3 Mirror(Vector3 point) => point with { Z = -point.Z };

    private static void Write(double[] values, int at, Vector3 point) =>
        (values[at], values[at + 1], values[at + 2]) = (point.X, point.Y, -point.Z);

    private static Vector3 Read(double[] values, int at) => new((float)values[at], (float)values[at + 1], (float)-values[at + 2]);

    private Node UpperArmOf(GraphicsCharacterRig rig, int side) =>
        _playerSkin?.Visual.Find(side == 0 ? "upperarm_l" : "upperarm_r") ?? rig.Shoulder(side);

    private Node ForearmOf(GraphicsCharacterRig rig, int side) =>
        _playerSkin?.Visual.Find(side == 0 ? "lowerarm_l" : "lowerarm_r") ?? rig.Elbow(side);

    // Surface points in the mesh's own renderer space, chosen once when the grip begins.
    private Vector3[] BindPalms(GraphicsCharacterRig rig, Held held)
    {
        var (item, copies) = (held.Item, held.Item.Set.Current);
        if (Scene.Nodes.FirstOrDefault(node => ReferenceEquals(node.Instances, copies))?.Mesh is not { } mesh) return [];
        var vertices = new List<double>();
        var indices = new List<int>();
        foreach (var primitive in mesh.Primitives)
        {
            var first = vertices.Count / 3;
            foreach (var point in primitive.Positions) vertices.AddRange([point.X, point.Y, -point.Z]);
            if (primitive.Indices is { } listed) foreach (var index in listed) indices.Add(first + (int)index);
            else for (var i = 0; i < primitive.Positions.Length; i++) indices.Add(first + i);
        }
        if (indices.Count == 0) return [];
        var (translation, rotation, scale) = (copies.Translation(item.Index), copies.Rotation(item.Index), copies.Scale(item.Index));
        Vector3 left = ShoulderOf(rig, 0), right = ShoulderOf(rig, 1);
        var top = translation.Y + item.Bottom + item.Height;
        var query = new double[9];
        for (var side = 0; side < 2; side++)
        {
            // Ask for the near side at a comfortable hand height, or around the point the player clicked.
            var point = side == 0 ? left : right;
            if (held.Contact is { } contact) point += contact - (left + right) / 2;
            else point.Y = (float)Math.Min(point.Y - .28, top - .25 * item.Height);
            Write(query, side * 3, Vector3.Transform(point - translation, Quaternion.Inverse(rotation)) / scale);
        }
        (query[6], query[7], query[8]) = (scale.X, scale.Y, scale.Z);
        var found = BrowserExports.GardenPalmAnchors([.. vertices], [.. indices], query);
        return Array.TrueForAll(found, double.IsFinite) ? [Read(found, 0), Read(found, 3)] : [];
    }

    private static void SlidePalms(Held held, double[] places)
    {
        if (held.Palms is { Length: 2 } palms) (palms[0], palms[1]) = (Read(places, 0), Read(places, 3));
    }

    // After the drawn body took its pose.
    private void RestPalms(GraphicsCharacterRig rig, Held held)
    {
        held.Palms ??= BindPalms(rig, held);
        if (held.Palms.Length != 2) return;
        var copies = held.Item.Set.Current;
        var index = held.Item.Index;
        var (sin, cos) = Math.SinCos(_sim.Yaw);
        ReadArms(rig);
        for (var side = 0; side < 2; side++)
        {
            Write(_palmArms, side * 15 + 9, Vector3.Transform(held.Palms[side] * copies.Scale(index), copies.Rotation(index)) + copies.Translation(index));
            // Elbows point down and outwards.
            var sign = side == 0 ? -1 : 1;
            (_palmArms[side * 15 + 12], _palmArms[side * 15 + 13], _palmArms[side * 15 + 14]) = (sign * cos, -.2, -sign * sin);
        }
        var spine = _playerSkin?.Visual.Find("spine_01") ?? rig.UpperBody;
        var pivot = spine.WorldMatrix.Translation;
        var bend = BrowserExports.GardenPalmBrace(_palmArms, pivot.X, pivot.Y, -pivot.Z, _sim.Yaw);
        if (bend > 0)
        {
            var (lean, rise) = Math.SinCos(bend);
            Aim(spine, pivot + Vector3.UnitY, pivot + Mirror(new((float)(sin * lean), (float)rise, (float)(cos * lean))));
            ReadArms(rig);
        }
        var solved = BrowserExports.SolveGardenPalms(_palmArms);
        for (var side = 0; side < 2; side++)
        {
            var forearm = ForearmOf(rig, side);
            Aim(UpperArmOf(rig, side), forearm.WorldMatrix.Translation, Read(solved, side * 6));
            Aim(forearm, PalmOf(rig, side), Read(solved, side * 6 + 3));
        }
    }

    // Shoulder, elbow and palm of each arm, in engine space.
    private void ReadArms(GraphicsCharacterRig rig)
    {
        for (var side = 0; side < 2; side++)
        {
            Write(_palmArms, side * 15, UpperArmOf(rig, side).WorldMatrix.Translation);
            Write(_palmArms, side * 15 + 3, ForearmOf(rig, side).WorldMatrix.Translation);
            Write(_palmArms, side * 15 + 6, PalmOf(rig, side));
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
