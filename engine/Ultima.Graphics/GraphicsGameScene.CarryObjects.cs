using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The scattered copies a player can lift. The engine measures and chooses them (WorldCarryChoice);
    // this scene supplies the meshes, the pointed copy and what its ray meets.
    private readonly Dictionary<GraphicsScatterSet, WorldCarryShape> _carryShapes = [];

    private WorldCarryItem<GraphicsScatterSet>? CarryItemOf(GraphicsScatterSet set, int index) =>
        WorldCarryChoice.Carriable(set) && CarryShapeOf(set) is { } shape ? WorldCarryItem<GraphicsScatterSet>.Of(set, index, shape) : null;

    private WorldCarryShape? CarryShapeOf(GraphicsScatterSet set)
    {
        if (_carryShapes.TryGetValue(set, out var known)) return known;
        if (Scene.Nodes.FirstOrDefault(node => ReferenceEquals(node.Instances, set.Current))?.Mesh is not { } mesh ||
            WorldCarryShape.Measure(mesh.Primitives.Select(primitive => primitive.Positions)) is not { } shape) return null;
        return _carryShapes[set] = shape;
    }

    // The copy to lift: the one under the pointer, or the best one in front of the player.
    private (WorldCarryItem<GraphicsScatterSet> Item, Vector3 Point)? SelectCarry(RayHit? pointer)
    {
        (GraphicsScatterSet, int, Vector3)? aimed = null;
        if (pointer is { } hit)
        {
            if (ScatterOf(hit.Node) is not { } set) return null;
            aimed = (set, hit.Instance, hit.Point);
        }
        var feet = PlayerHeightOnGround;
        var eye = ToGraphics(_sim.X, feet, _sim.Z) + new Vector3(0, .74f, 0);
        return WorldCarryChoice.Select(_garden.Scatters.All, CarryShapeOf, _sim.X, feet, _sim.Z, _sim.Yaw, aimed,
            (item, point) => ClearPath(item, eye, point));
    }

    // Nothing solid between the eyes and the hands' target.
    private bool ClearPath(WorldCarryItem<GraphicsScatterSet> item, Vector3 eye, Vector3 point)
    {
        var path = point - eye;
        var length = path.Length() - .04f;
        if (length <= 0) return true;
        var met = Scene.Raycast(new Ray(eye, Vector3.Normalize(path)), length, node => ScatterOf(node) is { } set ? set.Shape is not null :
            PlacementUid(node) is { } uid && _placementAssets.TryGetValue(uid, out var asset) && WorldObstacleRules.Label(asset, true) is not null);
        return met is not { } hit || ScatterOf(hit.Node) == item.Set && hit.Instance == item.Index;
    }

    // The solid objects touching a rectangle, without the held copy.
    private ReadOnlySpan<double> SolidBounds(double x, double z, double halfX, double halfZ) =>
        _held is { Attached: true, Item: var item }
            ? _garden.SolidsNear(x, z, halfX, halfZ, item.Set, item.Index) : _garden.SolidsNear(x, z, halfX, halfZ);
}
