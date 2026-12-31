using System.Numerics;
using Ultima.Terrain;

// An interrupted carry returns the object to where it was lifted, without a view.
internal static class WorldCarryOriginChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Vector3 home = new(1, .2f, -3), away = new(4, 1, -5);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, .7f);

        WorldCarryItem<WorldScatterSet> Item((double, double)? root)
        {
            var set = new WorldScatterSet("catalog:thing:", "prop.log", [home], [turn], []);
            return new(set, 0, root is null ? 1 : 2, .2, .2, .5, 0, .2, root, 2);
        }

        static bool Stands(WorldCarryItem<WorldScatterSet> item, Vector3 place, Quaternion rotation)
            => Vector3.Distance(item.Set.Translation(0), place) < 1e-5 && Math.Abs(Quaternion.Dot(item.Set.Rotation(0), rotation)) > .99999;

        var plant = Item((.2, .2));
        var origin = WorldCarryOrigin.Of(plant);
        plant.Set.Place(0, away, Quaternion.Identity, true);
        check("A plant leaves the ground with its first lift", origin.Uprooted && !origin.Moved);
        origin.Return(plant);
        check("An interrupted plant stands planted where it was", Stands(plant, home, turn) && !plant.Set.IsMoved(0));

        plant.Set.Place(0, away, Quaternion.Identity, true);
        origin = WorldCarryOrigin.Of(plant);
        plant.Set.Place(0, home, turn, true);
        check("A plant already out of the ground is not uprooted again", !origin.Uprooted && origin.Moved);
        origin.Return(plant);
        check("An object a player had moved returns to that place", Stands(plant, away, Quaternion.Identity) && plant.Set.IsMoved(0));

        check("An object without roots is never uprooted", !WorldCarryOrigin.Of(Item(null)).Uprooted);

        static PlayerCarry Reach(double seconds)
        {
            var lift = new WorldCarry();
            var carry = new PlayerCarry(.2, .2, .5, 0);
            lift.TryBegin(1, 2, 50);
            carry.Advance(lift, .01);
            carry.Advance(lift, seconds);
            return carry;
        }

        var hollows = new WorldRootHollows();
        plant = Item((.2, .2));
        check("Interrupted before the hands have it, the object stays in its place",
            !Reach(0).Return(plant, hollows) && Stands(plant, home, turn) && !plant.Set.IsMoved(0));

        var held = Reach(5);
        check("A plant stays rooted until the hands have it",
            Reach(0).TakeWhenReady(plant, hollows, 7) is null && hollows.All.Count == 0);
        held.TakeWhenReady(plant, hollows, 7);
        check("Lifting a rooted plant opens the soil where it stood", hollows.All.TryGetValue(plant.Id, out var hollow) &&
            Math.Abs(hollow.X - 1) < 1e-6 && Math.Abs(hollow.Y - .2 - WorldRootHollows.Lift) < 1e-6 && Math.Abs(hollow.Z - 3) < 1e-6 &&
            Math.Abs(hollow.Radius - .2 * WorldRootHollows.Spread) < 1e-9 && hollow.SinceMs == 7);
        plant.Stand(4, 1, 5, 0);
        check("An interrupted lift replants the plant and closes its soil",
            held.Return(plant, hollows) && hollows.All.Count == 0 && Stands(plant, home, turn) && !plant.Set.IsMoved(0));

        plant.Set.Place(0, away, Quaternion.Identity, true);
        hollows.Uproot(plant.Id, 1, .2, 3, 0, .2, 0);
        held = Reach(5);
        held.TakeWhenReady(plant, hollows, 9);
        check("Lifting a loose plant opens no new soil", hollows.All.Count == 1 && hollows.All[plant.Id].SinceMs == 0);
        plant.Stand(0, 0, 0, 1);
        check("A plant uprooted earlier returns loose and its soil stays bare",
            !held.Return(plant, hollows) && hollows.All.Count == 1 && Stands(plant, away, Quaternion.Identity) && plant.Set.IsMoved(0));

        var shared = WorldRelocation.Of(plant, 4, 1, 5, .5, hollows);
        check("An uprooted plant put down shares its place and the soil it left",
            shared.Id == plant.Id && (shared.X, shared.Y, shared.Z, shared.Yaw) == (4, 1, 5, .5) && shared.Hollow == hollows.All[plant.Id]);
        check("An object that left no soil shares only its place", WorldRelocation.Of(plant, 4, 1, 5, .5, new()).Hollow is null);

        held.Hold(plant, new(-.12f, 1, .4f), new(.12f, 1, .4f), .5);
        check("The garden's copy rides where the palms hold the object", Math.Abs(held.X) < 1e-5 && Math.Abs(held.Yaw - .5) < 1e-5 &&
            Stands(plant, new((float)held.X, (float)held.Y, (float)-held.Z), Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.5f)));
    }
}
