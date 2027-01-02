using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine measures and chooses the scattered copy a player lifts (WorldCarryChoice);
    // this scene supplies the pointed copy and what its ray meets.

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
        return WorldCarryChoice.Select(_garden.Scatters.All, _sim.X, feet, _sim.Z, _sim.Yaw, aimed,
            (item, point) => ClearPath(item, feet, point));
    }

    // Nothing solid between the eyes and the hands' target.
    private bool ClearPath(WorldCarryItem<GraphicsScatterSet> item, double feet, Vector3 point)
    {
        if (WorldCarryChoice.Sight(_sim.X, feet, _sim.Z, point) is not { } sight) return true;
        var met = Scene.Raycast(new Ray(sight.Eye, sight.Direction), sight.Length, node =>
            WorldCarryChoice.Blocks(ScatterOf(node), PlacementUid(node) is { } uid ? _garden.Placed.Asset(uid) : null));
        return met is not { } hit || ScatterOf(hit.Node) == item.Set && hit.Instance == item.Index;
    }

    // The solid objects touching a rectangle, without the held copy.
    private ReadOnlySpan<double> SolidBounds(double x, double z, double halfX, double halfZ) =>
        _held?.Loose is { } item
            ? _garden.SolidsNear(x, z, halfX, halfZ, item.Set, item.Index) : _garden.SolidsNear(x, z, halfX, halfZ);
}
