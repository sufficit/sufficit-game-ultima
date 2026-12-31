using System.Numerics;
using Ultima.Terrain;

// Where a carried or dragged object is left, and what the garden remembers of it, without a view.
internal static class WorldCarrySettleChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Vector3 home = new(1, .2f, -3);
        var scatters = new WorldScatters<WorldScatterSet>();

        WorldCarryItem<WorldScatterSet> Item(string prefix) =>
            new(new WorldScatterSet(prefix, "prop.log", [home], [], []), 0, 1, .2, .2, .5, 0, .2, null, 2);

        static bool Stands(WorldCarryItem<WorldScatterSet> item, Vector3 place, double yaw) =>
            Vector3.Distance(item.Set.Translation(0), place) < 1e-5 && Math.Abs(item.Yaw - yaw) < 1e-5;

        var held = Item("held:");
        held.Stand(4, 1, 5, .6);
        check("A held object follows the hands without a recorded place",
            Stands(held, new(4, 1, -5), .6) && held.Set.IsMoved(0) && !scatters.Relocations.ContainsKey(held.Id));

        scatters.PutDown(held, 6, .5, 7, -.4);
        check("An object put down is remembered where it stands",
            Stands(held, new(6, .5f, -7), -.4) && scatters.Relocations[held.Id].Translation == held.Set.Translation(0));

        // The solver pushes the object by a fraction of a millimetre more than the journal keeps.
        var pushed = Item("pushed:");
        var drag = new PlayerDrag(0, .2, .2, .5, 0, new double[10]);
        drag.Follow(1, .2, 3);
        var frame = new double[18];
        (frame[0], frame[2], frame[4], frame[5], frame[6]) = (.1, .3, .1004, .2, .3);
        drag.Take(new PlayerSimulation(), frame);
        check("The garden's copy follows the step that pulled the object",
            drag.Lead(pushed) && Stands(pushed, new((float)drag.X, (float)drag.Y, (float)-drag.Z), drag.Yaw) && pushed.Set.IsMoved(0));
        check("A dragged object is shared and remembered in whole millimetres",
            scatters.Release(pushed, drag) && Math.Abs(drag.X - 1.1) < 1e-9 && Stands(pushed, new(1.1f, .3f, -3.2f), .3) &&
            scatters.Relocations[pushed.Id].Translation == pushed.Set.Translation(0));

        var still = Item("still:");
        PlayerDrag Grip() => new(0, .2, .2, .5, 0, new double[10]);
        check("A step that pulls nothing leaves the copy planted", !Grip().Lead(still) && Stands(still, home, 0) && !still.Set.IsMoved(0));
        check("An object released without moving stays planted and is not shared",
            !scatters.Release(still, Grip()) && Stands(still, home, 0) && !still.Set.IsMoved(0) && !scatters.Relocations.ContainsKey(still.Id));

        scatters.Relocations[still.Id] = (new(8, 0, -9), Quaternion.Identity);
        check("An object another player moved meanwhile takes that place",
            !scatters.Release(still, Grip()) && Stands(still, new(8, 0, -9), 0) && still.Set.IsMoved(0));
    }
}
