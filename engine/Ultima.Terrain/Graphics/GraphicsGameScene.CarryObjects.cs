using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The scattered copies a player can lift: their measures, which one is in reach and what stands around them.
    // The rules are the engine's (WorldCarry, WorldAssetPhysics); this scene supplies the geometry.
    private readonly Dictionary<GraphicsScatterSet, CarryShape> _carryShapes = [];

    // Local bounds of a prototype and its widest horizontal reach where the hands close.
    private sealed record CarryShape(Vector3 Min, Vector3 Max, double Reach);

    private sealed record CarryItem(GraphicsScatterSet Set, int Index, int Kind, double HalfX, double HalfZ, double Height, double Bottom,
        double Reach, (double Radius, double Depth)? Root, double Mass)
    {
        internal string Id => Set.ResourceId(Index);
    }

    // Only the garden's own scatters have ids the server accepts; workshop objects follow the world journal.
    private static bool Carriable(GraphicsScatterSet set) => WorldAssetPhysics.Kind(set.Asset) > 0 &&
        (set.ResourceId(0).StartsWith("catalog:", StringComparison.Ordinal) || set.ResourceId(0).StartsWith("scenery:", StringComparison.Ordinal));

    private CarryItem? CarryItemOf(GraphicsScatterSet set, int index)
    {
        if (!Carriable(set) || CarryShapeOf(set) is not { } shape) return null;
        var scale = Vector3.Abs(set.Current.Scale(index));
        var size = (shape.Max - shape.Min) * scale;
        double halfX = size.X / 2, halfZ = size.Z / 2;
        var kind = WorldAssetPhysics.Kind(set.Asset);
        // A rooted plant comes out with its clod of earth.
        (double, double)? root = kind == 2 ? WorldAssetPhysics.RootBall(halfX, halfZ, size.Y) : null;
        var mass = WorldAssetPhysics.Mass(set.Asset, size.X, size.Y, size.Z) +
            (root is null ? 0 : WorldAssetPhysics.RootBallMass(halfX, halfZ, size.Y));
        var reach = shape.Reach * Math.Max(scale.X, scale.Z);
        return new(set, index, kind, halfX, halfZ, size.Y, shape.Min.Y * set.Current.Scale(index).Y,
            reach > 0 ? reach : double.PositiveInfinity, root, mass);
    }

    private CarryShape? CarryShapeOf(GraphicsScatterSet set)
    {
        if (_carryShapes.TryGetValue(set, out var known)) return known;
        if (Scene.Nodes.FirstOrDefault(node => ReferenceEquals(node.Instances, set.Current))?.Mesh is not { } mesh) return null;
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions) (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
        if (!(max.X >= min.X)) return null;
        double from = min.Y + .18 * (max.Y - min.Y), to = min.Y + .38 * (max.Y - min.Y), reach = 0;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions)
                if (point.Y >= from && point.Y <= to) reach = Math.Max(reach, double.Hypot(point.X, point.Z));
        return _carryShapes[set] = new(min, max, reach);
    }

    // The copy to lift: the one under the pointer, or the best one in front of the player.
    private CarryItem? SelectCarry(RayHit? pointer)
    {
        var items = new List<(CarryItem Item, Vector3 Point)>();
        var values = new List<double>();
        var feet = PlayerHeightOnGround;
        var player = ToGraphics(_x, feet, _z);
        foreach (var set in _scatters)
        {
            if (!Carriable(set)) continue;
            for (var i = 0; i < set.Current.Count; i++)
            {
                if (pointer is { } hit && (ScatterOf(hit.Node) != set || hit.Instance != i)) continue;
                var place = set.Current.Translation(i);
                // The largest garden object is well inside this square; most copies stop here.
                if (!set.Current.IsVisible(i) || Math.Abs(place.X - player.X) > 8 || Math.Abs(place.Z - player.Z) > 8) continue;
                if (CarryItemOf(set, i) is not { } item || CarryShapeOf(set) is not { } shape) continue;
                var point = pointer?.Point ?? NearestOn(set.Current, i, shape, player);
                items.Add((item, point));
                values.AddRange([point.X, point.Y, -point.Z, 0, Math.Max(2 * Math.Max(item.HalfX, item.HalfZ), item.Height), item.Height, item.Kind]);
            }
        }
        double[] packed = [.. values];
        var yaw = pointer is { } aimed ? Math.Atan2(aimed.Point.X - _x, -aimed.Point.Z - _z) : _yaw;
        while (true)
        {
            var index = BrowserExports.SelectCarryObject(_x, feet, _z, yaw, packed);
            if (index < 0) return null;
            var (item, point) = items[index];
            if (ClearPath(item, player + new Vector3(0, .74f, 0), point)) return item;
            packed[index * WorldCarry.CandidateStride + 6] = 0;
        }
    }

    // The player projected onto the copy's turned footprint, at half its height.
    private static Vector3 NearestOn(NodeInstances copies, int index, CarryShape shape, Vector3 player)
    {
        var (rotation, scale) = (copies.Rotation(index), copies.Scale(index));
        var local = Vector3.Transform(player - copies.Translation(index), Quaternion.Inverse(rotation)) / scale;
        local = Vector3.Clamp(local, shape.Min, shape.Max) with { Y = (shape.Min.Y + shape.Max.Y) / 2 };
        return Vector3.Transform(local * scale, rotation) + copies.Translation(index);
    }

    // Nothing solid between the eyes and the hands' target.
    private bool ClearPath(CarryItem item, Vector3 eye, Vector3 point)
    {
        var path = point - eye;
        var length = path.Length() - .04f;
        if (length <= 0) return true;
        var met = Scene.Raycast(new Ray(eye, Vector3.Normalize(path)), length, node => ScatterOf(node) is { } set ? set.Shape is not null :
            PlacementUid(node) is { } uid && _placementAssets.TryGetValue(uid, out var asset) && WorldObstacleRules.Label(asset, true) is not null);
        return met is not { } hit || ScatterOf(hit.Node) == item.Set && hit.Instance == item.Index;
    }

    // World bounds (engine x, z and height ranges) of the solid objects touching a rectangle, without the held copy.
    private double[] SolidBounds(double x, double z, double halfX, double halfZ)
    {
        var values = new List<double>();
        void Add(GraphicsObstacleShape shape, Vector3 translation, Quaternion rotation, Vector3 scale)
        {
            var (min, max) = shape.WorldBounds(translation, rotation, scale);
            if (min.X < x + halfX && max.X > x - halfX && -max.Z < z + halfZ && -min.Z > z - halfZ)
                values.AddRange([min.X, max.X, -max.Z, -min.Z, min.Y, max.Y]);
        }
        foreach (var set in _scatters)
        {
            if (set.Shape is not { } shape) continue;
            for (var i = 0; i < set.Current.Count; i++)
                if (set.Current.IsVisible(i) && !Holds(set, i)) Add(shape, set.Current.Translation(i), set.Current.Rotation(i), set.Current.Scale(i));
        }
        foreach (var (node, shape) in _placementShapes)
            if (node.Visible && _placements.ContainsValue(node)) Add(shape, node.Translation, node.Rotation, node.Scale);
        return [.. values];
    }
}
