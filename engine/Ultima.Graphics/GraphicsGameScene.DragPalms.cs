using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The palms resting on a dragged object, the port of game-palm-contact.js: the engine (WorldPalmContact) finds the
    // surface points, the forward brace and the arm angles; GraphicsPlayerPalms aims the drawn bones at its answers.
    private readonly GraphicsPlayerPalms _palmRest = new();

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
        if (held.Drag is not { } drag) return [];
        drag.Follow(translation.X, translation.Y, -translation.Z);
        Vector3 middle = GraphicsPlayerPalms.Mirror((left + right) / 2);
        Vector3? contact = held.Contact is { } chosen ? GraphicsPlayerPalms.Mirror(chosen) : null;
        var query = new double[9];
        for (var side = 0; side < 2; side++)
        {
            var goal = drag.PalmGoal(GraphicsPlayerPalms.Mirror(side == 0 ? left : right), middle, contact);
            var point = GraphicsPlayerPalms.Mirror(goal);
            GraphicsPlayerPalms.Write(query, side * 3, Vector3.Transform(point - translation, Quaternion.Inverse(rotation)) / scale);
        }
        (query[6], query[7], query[8]) = (scale.X, scale.Y, scale.Z);
        var found = _playerSession.BindPalms([.. vertices], [.. indices], query);
        return Array.TrueForAll(found, double.IsFinite) ? [GraphicsPlayerPalms.Read(found, 0), GraphicsPlayerPalms.Read(found, 3)] : [];
    }

    private static void SlidePalms(Held held, double[] places)
    {
        if (held.Palms is { Length: 2 } palms) (palms[0], palms[1]) = (GraphicsPlayerPalms.Read(places, 0), GraphicsPlayerPalms.Read(places, 3));
    }

    // After the drawn body took its pose.
    private void RestPalms(GraphicsCharacterRig rig, Held held)
    {
        held.Palms ??= BindPalms(rig, held);
        if (held.Palms.Length != 2) return;
        _palmRest.Rest(_playerSession, rig, _playerAvatar?.Arms, OnLoad(held, held.Palms[0]), OnLoad(held, held.Palms[1]), _sim.Yaw);
    }

    // A point of the load's own space, where the load stands now.
    private static Vector3 OnLoad(Held held, Vector3 point)
    {
        var (copies, index) = (held.Item.Set.Current, held.Item.Index);
        return Vector3.Transform(point * copies.Scale(index), copies.Rotation(index)) + copies.Translation(index);
    }
}
