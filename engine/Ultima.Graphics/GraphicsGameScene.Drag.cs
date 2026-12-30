using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Pushing and pulling an object too heavy to lift, the port of game-carry.js moveDrag: the engine
    // decides grip, speed, slope and impact (WorldDrag) and keeps the object's state (PlayerDrag); the scene shows it.

    // The engine gripped the object (PlayerSession.Grab): the scene keeps what it needs to show it.
    private void HoldDrag(WorldCarryItem<GraphicsScatterSet> item, Vector3 point, bool picked)
    {
        _held = new(item)
        {
            // The engine's array is shared; this drag blends its own copy.
            Drag = new(item.Yaw, item.HalfX, item.HalfZ, item.Height, item.Bottom, [.. WorldDragSession.Pose]),
            Contact = picked ? point : null
        };
        _garden.Touch();
    }

    // The solids around the held object, which the engine checks before moving it; nothing to check at rest.
    private ReadOnlySpan<double> SolidsAroundDrag()
    {
        if (_held is not { Drag: { } drag, Item: var item }) return [];
        var place = item.Set.Current.Translation(item.Index);
        drag.Follow(place.X, place.Y, -place.Z);
        var radius = item.HalfX + item.HalfZ + .10;
        return _sim.Moving ? SolidBounds(drag.X, drag.Z, radius, radius) : [];
    }

    // Shows what the engine's step did to the held object.
    private void ShowDrag()
    {
        if (_held is not { Drag: { } drag, Item: var item } held) return;
        if (drag.Released)
        {
            ReleaseDrag();
            return;
        }
        if (drag.Slid) SlidePalms(held, drag.Palms);
        if (!drag.Pulled) return;
        item.Stand(drag.X, drag.Y, drag.Z, drag.Yaw);
        FollowRootBall(item);
    }

    // A click on the held object moves the grip towards that point.
    private void AimDrag(Held held, Ray ray)
    {
        var target = PickGarden(ray);
        if (held.Drag is not { } drag || target is not { } hit || ScatterOf(hit.Node) != held.Item.Set || hit.Instance != held.Item.Index) return;
        var place = held.Item.Set.Current.Translation(held.Item.Index);
        _playerSession.Drag.Aim(hit.Point.X - place.X, place.Z - hit.Point.Z, drag.Yaw);
    }

    private void ReleaseDrag()
    {
        if (_held is not { Drag: { } drag } held) return;
        var item = held.Item;
        if (_garden.Scatters.Release(item, drag)) ShareRelocation(item, drag.X, drag.Y, drag.Z, drag.Yaw);
        FollowRootBall(item);
        EndCarry();
        CutScenery();
        Notice(WorldCarryNotices.Released);
    }
}
