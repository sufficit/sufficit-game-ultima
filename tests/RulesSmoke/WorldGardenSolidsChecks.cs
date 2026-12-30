using System.Numerics;
using Ultima.Terrain;

// The solid objects around a place, as a carried or dragged object asks for them.
internal static class WorldGardenSolidsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var shape = new ObstacleShape([a, b, top, b, c, top, c, a, top]);
        var edits = new WorldEditJournal();
        var garden = new WorldGardenObjects<WorldScatterSet>();
        var logs = new WorldScatterSet("log:", "prop.log", [new(10, 0, -4), new(11, 0, -4)], [], [], shape, .5);
        garden.Scatters.Add(logs, (_, _) => 0, edits);
        garden.Scatters.Add(new("grass:", "test.grass", [new(10, 0, -4)], [], []), (_, _) => 0, edits);
        var placed = new WorldPlacedObject("test.pyramid", new(30, 2, -4), Quaternion.Identity, Vector3.One, true, .5, () => shape);
        garden.Placed.Set("one", placed);

        check("A solid gives its x, z and height ranges in engine axes",
            garden.SolidsNear(10, 4, .2, .2).SequenceEqual([9.5, 10.5, 3.5, 4.5, 0, 1]));
        check("A place on the other side of the mirrored axis touches nothing", garden.SolidsNear(10, -4, .2, .2).IsEmpty);
        check("Edges that only meet do not touch", garden.SolidsNear(9, 4, .5, .5).IsEmpty);
        check("Every solid in the rectangle is listed", garden.SolidsNear(10.5, 4, 1, 1).Length == 12);
        check("The carried copy is left out, the others stay",
            garden.SolidsNear(10.5, 4, 1, 1, logs, 0).SequenceEqual([10.5, 11.5, 3.5, 4.5, 0, 1]));
        check("An object placed on the map counts at its own height",
            garden.SolidsNear(30, 4, .2, .2).SequenceEqual([29.5, 30.5, 3.5, 4.5, 2, 3]));

        placed.Shown = false;
        garden.Scatters.Collected.Add("log:0");
        garden.Scatters.Refresh((_, _) => 0, edits);
        check("Collected objects are no longer solid",
            garden.SolidsNear(30, 4, .2, .2).IsEmpty && garden.SolidsNear(10, 4, .2, .2).IsEmpty);
    }
}
