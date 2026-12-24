using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Pushing and pulling an object too heavy to lift, the port of game-carry.js moveDrag: the engine (WorldDrag)
    // decides grip, speed, slope and impact; the scene moves the player and the copy by what it answers.
    private readonly double[] _dragStep = new double[4];

    private bool BeginDrag(CarryItem item, Vector3 point, bool picked)
    {
        var (place, rotation) = (item.Set.Current.Translation(item.Index), item.Set.Current.Rotation(item.Index));
        var yaw = -2 * Math.Atan2(rotation.Y, rotation.W);
        if (!BrowserExports.BeginGardenDrag(item.Mass, place.X, -place.Z, yaw, _x, _z, _yaw, point.X, -point.Z)) return false;
        _held = new(item, 0)
        {
            Attached = true,
            // The engine's array is shared; this drag blends its own copy.
            DragPose = (double[])BrowserExports.GardenDragPose().Clone(),
            FromYaw = yaw,
            Contact = picked ? point : null
        };
        _obstaclesDirty = true;
        return true;
    }

    // Replaces the walking step while an object is held on the ground: engine x, z, body yaw and distance walked.
    private double[]? DragStep(double forwardX, double forwardZ, double delta, bool tunnels)
    {
        if (_held is not { DragPose: { } pose } held) return null;
        (_dragStep[0], _dragStep[1], _dragStep[2], _dragStep[3]) = (_x, _z, _yaw, 0);
        if (_frozen) return _dragStep;
        if (!BrowserExports.CanHandleCarry())
        {
            ReleaseDrag();
            return _dragStep;
        }
        var item = held.Item;
        var place = item.Set.Current.Translation(item.Index);
        double x = place.X, z = -place.Z, inputX = _input[0] + _input[2], inputZ = _input[1] + _input[3];
        var radius = item.HalfX + item.HalfZ + .10;
        var frame = BrowserExports.MoveGardenDrag(_x, PlayerHeightOnGround, _z, x, z, held.FromYaw, item.HalfX, item.HalfZ, item.Height,
            place.Y + item.Bottom, forwardX, forwardZ, inputX, inputZ, delta, tunnels,
            inputX != 0 || inputZ != 0 ? SolidBounds(x, z, radius, radius) : []);
        // Torso, shoulder, elbow and finger curl.
        (pose[1], pose[2], pose[3], pose[7]) = (frame[7], frame[8], frame[9], frame[10]);
        _dragStep[2] = frame[3];
        if (frame[0] == 0 && frame[1] == 0) return _dragStep;
        (_dragStep[0], _dragStep[1], _dragStep[3]) = (_x + frame[0], _z + frame[1], double.Hypot(frame[0], frame[1]));
        if (frame[11] != 0)
        {
            // Walking along the held face: the hands move, the object stays.
            SlidePalms(held, frame);
            return _dragStep;
        }
        held.FromYaw += frame[6];
        held.DragMoved = true;
        item.Set.Place(item.Index, ToGraphics(x + frame[4], frame[2] - item.Bottom, z + frame[5]), Turned(held.FromYaw), true);
        FollowRootBall(item);
        return _dragStep;
    }

    // A click on the held object moves the grip towards that point.
    private void AimDrag(Held held, Ray ray)
    {
        var target = Scene.Raycast(ray, 400, node => _chunks.ContainsValue(node) || ScatterOf(node) is not null || PlacementUid(node) is not null);
        if (target is not { } hit || ScatterOf(hit.Node) != held.Item.Set || hit.Instance != held.Item.Index) return;
        var place = held.Item.Set.Current.Translation(held.Item.Index);
        BrowserExports.AimGardenGrip(hit.Point.X - place.X, place.Z - hit.Point.Z, held.FromYaw);
    }

    private void ReleaseDrag()
    {
        if (_held is not { DragPose: not null } held) return;
        var item = held.Item;
        if (held.DragMoved)
        {
            var spot = item.Set.Current.Translation(item.Index);
            // The journal keeps millimetres; placing the same values keeps every client identical.
            double x = Math.Round((double)spot.X, 3), y = Math.Round((double)spot.Y, 3), z = Math.Round(-(double)spot.Z, 3);
            var place = (Translation: ToGraphics(x, y, z), Rotation: Turned(held.FromYaw));
            _relocations[item.Id] = place;
            item.Set.Place(item.Index, place.Translation, place.Rotation, true);
            ShareRelocation(item, x, y, z, held.FromYaw);
        }
        // Another player may have moved it while it was held here without moving.
        else if (_relocations.TryGetValue(item.Id, out var shared)) item.Set.Place(item.Index, shared.Translation, shared.Rotation, true);
        FollowRootBall(item);
        EndCarry();
        CutScenery();
        Notice("Objeto solto.");
    }
}
