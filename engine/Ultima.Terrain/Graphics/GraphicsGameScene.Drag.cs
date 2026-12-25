using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Pushing and pulling an object too heavy to lift, the port of game-carry.js moveDrag: the engine
    // decides grip, speed, slope and impact (WorldDrag) and keeps the object's state (PlayerDrag); the scene shows it.

    private bool BeginDrag(CarryItem item, Vector3 point, bool picked)
    {
        var (place, rotation) = (item.Set.Current.Translation(item.Index), item.Set.Current.Rotation(item.Index));
        var yaw = -2 * Math.Atan2(rotation.Y, rotation.W);
        if (!BrowserExports.BeginGardenDrag(item.Mass, place.X, -place.Z, yaw, _sim.X, _sim.Z, _sim.Yaw, point.X, -point.Z)) return false;
        _held = new(item, 0)
        {
            Attached = true,
            // The engine's array is shared; this drag blends its own copy.
            Drag = new(yaw, item.HalfX, item.HalfZ, item.Height, item.Bottom, (double[])BrowserExports.GardenDragPose().Clone()),
            Contact = picked ? point : null
        };
        _obstaclesDirty = true;
        return true;
    }

    // Replaces the walking step while an object is held on the ground: engine x, z, body yaw and distance walked.
    private double[]? DragStep(double forwardX, double forwardZ, double delta, bool tunnels)
    {
        if (_held is not { Drag: { } drag } held) return null;
        if (_sim.Frozen) return drag.Stay(_sim);
        if (!BrowserExports.CanHandleCarry())
        {
            ReleaseDrag();
            return drag.Stay(_sim);
        }
        var item = held.Item;
        var place = item.Set.Current.Translation(item.Index);
        drag.Follow(place.X, place.Y, -place.Z);
        var radius = item.HalfX + item.HalfZ + .10;
        var frame = BrowserExports.DragPlayer(_sim, drag, forwardX, forwardZ, delta, tunnels,
            _sim.Moving ? SolidBounds(drag.X, drag.Z, radius, radius) : []);
        if (drag.Slid) SlidePalms(held, frame);
        if (!drag.Pulled) return drag.Step;
        item.Set.Place(item.Index, ToGraphics(drag.X, drag.Y, drag.Z), Turned(drag.Yaw), true);
        FollowRootBall(item);
        return drag.Step;
    }

    // A click on the held object moves the grip towards that point.
    private void AimDrag(Held held, Ray ray)
    {
        var target = PickGarden(ray);
        if (held.Drag is not { } drag || target is not { } hit || ScatterOf(hit.Node) != held.Item.Set || hit.Instance != held.Item.Index) return;
        var place = held.Item.Set.Current.Translation(held.Item.Index);
        BrowserExports.AimGardenGrip(hit.Point.X - place.X, place.Z - hit.Point.Z, drag.Yaw);
    }

    private void ReleaseDrag()
    {
        if (_held is not { Drag: { } drag } held) return;
        var item = held.Item;
        if (drag.Moved)
        {
            var spot = item.Set.Current.Translation(item.Index);
            // The journal keeps millimetres; placing the same values keeps every client identical.
            double x = Math.Round((double)spot.X, 3), y = Math.Round((double)spot.Y, 3), z = Math.Round(-(double)spot.Z, 3);
            var place = (Translation: ToGraphics(x, y, z), Rotation: Turned(drag.Yaw));
            _relocations[item.Id] = place;
            item.Set.Place(item.Index, place.Translation, place.Rotation, true);
            ShareRelocation(item, x, y, z, drag.Yaw);
        }
        // Another player may have moved it while it was held here without moving.
        else if (_relocations.TryGetValue(item.Id, out var shared)) item.Set.Place(item.Index, shared.Translation, shared.Rotation, true);
        FollowRootBall(item);
        EndCarry();
        CutScenery();
        Notice("Objeto solto.");
    }
}
