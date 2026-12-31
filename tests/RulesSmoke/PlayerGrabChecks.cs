using System.Numerics;
using Ultima.Terrain;

// Whether a player lifts, drags or leaves an object, without a view.
internal static class PlayerGrabChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        var player = new PlayerSession();
        player.Configure(PlayerSession.DefaultBody, ground.Surface);
        player.ResetPosture(1);
        var capacity = player.CarryCapacity;
        var solid = new ObstacleShape([Vector3.Zero, Vector3.UnitX, Vector3.UnitY]);
        // The player stands at the origin looking along +Z, which the renderer mirrors.
        Vector3 near = new(0, .3f, -.5f), far = new(0, .3f, -1.2f);

        static WorldCarryItem<WorldScatterSet> Item(double mass, int kind, ObstacleShape? shape)
        {
            var set = new WorldScatterSet("catalog:thing:", "prop.log", [new(0, 0, -.7f)], [], [], shape);
            return new(set, 0, kind, .2, .2, .5, 0, .2, null, mass);
        }

        PlayerGrab Take(WorldCarryItem<WorldScatterSet> item, Vector3 point)
        {
            player.EndCarry();
            return player.Grab(item, point, 0, 0, 0);
        }

        check("A light object is lifted", Take(Item(2, 1, solid), near) == PlayerGrab.Lifted && player.Carry.Active && !player.Drag.Active);
        check("A solid object too heavy for the arms is dragged",
            Take(Item(capacity * 2, 1, solid), near) == PlayerGrab.Dragged && player.Drag.Active && !player.Carry.Active);
        check("A dragged object must be within reach, on the player's side of the mirrored axis",
            Take(Item(capacity * 2, 1, solid), far) == PlayerGrab.OutOfReach && !player.Drag.Active &&
            Take(Item(capacity * 2, 1, solid), far with { Z = 1.2f }) == PlayerGrab.OutOfReach);
        check("An object beyond every strength stays", Take(Item(capacity * 4, 1, solid), near) == PlayerGrab.TooHeavy && !player.Drag.Active);
        check("A heavy object without a solid shape is not dragged", Take(Item(capacity * 2, 1, null), near) == PlayerGrab.TooHeavy);

        var plant = Item(capacity * 2, 2, solid);
        var rooted = Take(plant, near);
        check("A plant in its place is rooted, and a loose object never is", plant.Rooted && !Item(2, 1, solid).Rooted);
        check("Lifting a rooted plant tells it is uprooted",
            WorldCarryNotices.Grabbed(PlayerGrab.Lifted, plant, .4).StartsWith("Arrancando ", StringComparison.Ordinal));
        plant.Set.Place(0, plant.Set.Translation(0), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.5f), true);
        check("A rooted plant is not dragged, and one out of the ground is",
            rooted == PlayerGrab.TooHeavy && Take(plant, near) == PlayerGrab.Dragged);
        check("A plant already out of the ground is taken like a loose object", !plant.Rooted &&
            WorldCarryNotices.Grabbed(PlayerGrab.Lifted, plant, .4).StartsWith("Pegando ", StringComparison.Ordinal));
        check("A copy's yaw is read in engine axes", Math.Abs(plant.Yaw - .5) < 1e-6);

        var (drag, other) = (plant.BeginDrag(), plant.BeginDrag());
        check("A drag begins where the object stands, in engine axes, with its measures",
            drag is { X: 0, Y: 0, HalfX: .2, HalfZ: .2, Height: .5, Bottom: 0, Moved: false } &&
            Math.Abs(drag.Z - .7) < 1e-6 && Math.Abs(drag.Yaw - .5) < 1e-6);
        drag.Pose[1] = 9;
        check("Each drag blends its own arm pose", other.Pose[1] != 9 && WorldDragSession.Pose[1] != 9);
        plant.Set.Place(0, new(1, 2, -3), plant.Set.Rotation(0), true);
        drag.Follow(plant);
        check("A drag follows an object another player moved", drag is { X: 1, Y: 2, Z: 3, Moved: false });

        // The same point of a tilted, turned and scaled copy, in renderer axes and in the engine's.
        var turn = Quaternion.CreateFromYawPitchRoll(.7f, .3f, -.2f);
        Vector3 at = new(1, 2, -3), size = new(2, 1, .5f), point = new(.4f, .6f, -.8f);
        var tilted = new WorldCarryItem<WorldScatterSet>(new("catalog:thing:", "prop.log", [at], [turn], [size]), 0, 1, .2, .2, .5, 0, .2, null, 1);
        var drawn = Vector3.Transform(point * size, turn) + at;
        check("A tilted and scaled copy stands at the same place in engine axes",
            Vector3.Distance(tilted.Place.World(point with { Z = -point.Z }), drawn with { Z = -drawn.Z }) < 1e-5f);
        player.EndCarry();
    }
}
