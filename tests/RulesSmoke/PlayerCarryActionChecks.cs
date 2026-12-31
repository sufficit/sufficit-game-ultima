using System.Numerics;
using Ultima.Terrain;

// What the carry button does and when a lifted object leaves its place, without a view.
internal static class PlayerCarryActionChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        var player = new PlayerSession();
        player.Configure(PlayerSession.DefaultBody, ground.Surface);
        player.ResetPosture(1);
        var solid = new ObstacleShape([Vector3.Zero, Vector3.UnitX, Vector3.UnitY]);

        WorldCarryItem<WorldScatterSet> Item(double mass)
        {
            var set = new WorldScatterSet("catalog:thing:", "prop.log", [new(0, .1f, -.7f)], [], [], solid);
            return new(set, 0, 1, .2, .2, .5, 0, .2, null, mass);
        }

        PlayerGrab Take(double mass) => player.Grab(Item(mass), new(0, .3f, -.5f), 0, 0, 0);

        var body = new PlayerSimulation();
        check("A click with free hands takes an object", player.CarryClick(body) == PlayerCarryClick.Grab);
        check("Free hands take an object", player.CarryAction == PlayerCarryAction.Grab);
        check("Lifted, the same button puts it down",
            Take(2) == PlayerGrab.Lifted && player.CarryAction == PlayerCarryAction.PutDown);
        check("A click does nothing while an object is lifted", player.CarryClick(body) == PlayerCarryClick.Nothing);
        player.Posture.Toggle(PlayerPosture.Kind.Lying);
        check("A lifted object is not put down without footing", player.CarryAction == PlayerCarryAction.NoFooting);

        player.EndCarry();
        player.ResetPosture(1);
        check("Dragged, the same button lets it go",
            Take(player.CarryCapacity * 2) == PlayerGrab.Dragged && player.CarryAction == PlayerCarryAction.Release);
        check("A click moves the grip of a dragged object", player.CarryClick(body) == PlayerCarryClick.Aim);
        body.Frozen = true;
        check("A frozen player keeps the grip where it is", player.CarryClick(body) == PlayerCarryClick.Nothing);
        player.Posture.Toggle(PlayerPosture.Kind.Lying);
        check("A dragged object is let go in any posture", player.CarryAction == PlayerCarryAction.Release);
        player.EndCarry();
        check("Free hands also need footing", player.CarryAction == PlayerCarryAction.NoFooting);

        var item = Item(2);
        var lift = new WorldCarry();
        var held = new PlayerCarry(.2, .2, .5, 0);
        lift.TryBegin(1, 2, 50);
        held.Advance(lift, .01);
        check("An object stays in its place until the hands have it",
            held.TakeWhenReady(item, new(), 0) is null && !held.Attached && held.Origin is null);
        held.Advance(lift, 5);
        var origin = held.TakeWhenReady(item, new(), 0);
        check("It leaves from where it stood, in engine axes", origin is not null && ReferenceEquals(origin, held.Origin) &&
            held.Attached && Math.Abs(held.Y - .1) < 1e-6 && Math.Abs(held.Z - .7) < 1e-6);
        check("It leaves only once", held.TakeWhenReady(item, new(), 0) is null && held.Origin is not null);

        var chosen = new Vector3(0, .3f, .5f);
        check("Hands that could not take an object hold nothing",
            PlayerHeld<WorldScatterSet>.Of(PlayerGrab.TooHeavy, item, chosen) is null &&
            PlayerHeld<WorldScatterSet>.Of(PlayerGrab.OutOfReach, item, chosen) is null);
        var lifted = PlayerHeld<WorldScatterSet>.Of(PlayerGrab.Lifted, item, chosen);
        check("A lifted object still blocks while the arms reach for it",
            lifted is { Attached: false, Loose: null, Drag: null, Contact: null } && !lifted.Has(item.Set, 0));
        lifted?.Carry.Take(0, 0, 0, 0);
        check("It blocks nobody once the hands have it, and only that copy",
            lifted is { Attached: true } && ReferenceEquals(lifted.Loose, item) && lifted.Has(item.Set, 0) &&
            !lifted.Has(item.Set, 1) && !lifted.Has(Item(2).Set, 0));
        var dragged = PlayerHeld<WorldScatterSet>.Of(PlayerGrab.Dragged, item, chosen);
        check("A dragged object is in the hands at once, held at the chosen point",
            dragged is { Attached: true, Drag: not null } && dragged.Contact == chosen && dragged.Has(item.Set, 0));

        var reached = Item(2);
        var reach = new WorldCarry();
        reach.TryBegin(1, 2, 50);
        var arms = PlayerHeld<WorldScatterSet>.Of(PlayerGrab.Lifted, reached, null);
        check("The arms follow the lift until the object leaves its place",
            arms is not null && arms.Advance(reach, 5) && ReferenceEquals(arms.Pose, arms.Carry.Pose) &&
            arms.TakeWhenReady(new(), 0) is not null && arms.Attached);
        check("The arms of a drag follow its grip and lift nothing",
            dragged is { Drag: { } grip } && ReferenceEquals(dragged.Pose, grip.Pose) && !dragged.Advance(reach, 5) &&
            dragged.TakeWhenReady(new(), 0) is null && !dragged.Carry.Attached);
        var before = arms?.Gone;
        reached.Set.Refresh((_, _, _, _) => true);
        check("An object that left the garden is no longer held", before == false && arms?.Gone == true);

        Vector3[] triangle = [new(0, 0, 1), new(1, 0, 2), new(0, 1, 3)];
        var surface = WorldLoadSurface.Of([(triangle, null), (triangle, [2, 1, 0])]);
        check("The parts of a load join into one surface in engine axes",
            surface is not null && surface.Vertices.Length == 18 && surface.Vertices[2] == -1 && surface.Vertices[17] == -3 &&
            surface.Indices.SequenceEqual([0, 1, 2, 5, 4, 3]));
        check("A load without triangles offers no surface to the palms",
            WorldLoadSurface.Of([]) is null && WorldLoadSurface.Of([(triangle, [])]) is null);
    }
}
