using System.Numerics;
using Ultima.Terrain;

// Which scattered copy a player lifts, and the measures it is lifted with.
internal static class WorldCarryChoiceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var shape = WorldCarryShape.Measure([[new(-.2f, 0, -.1f), new(.2f, 1, .1f)], [new(.3f, .3f, .4f)]])!;
        check("A model is measured over all its parts, with its reach at hand height",
            shape.Min == new Vector3(-.2f, 0, -.1f) && shape.Max == new Vector3(.3f, 1, .4f) && Math.Abs(shape.Reach - .5) < 1e-6);
        check("A model without points has no measures", WorldCarryShape.Measure([]) is null);

        var cube = new WorldCarryShape(new(-.1f, -.1f, -.1f), new(.1f, .1f, .1f), .1);
        WorldScatterSet Logs(string id, params Vector3[] places) => new(id, "prop.log", places, [], []) { Parts = [[new(-.1f, -.1f, -.1f), new(.1f, .1f, .1f)]] };
        var big = new WorldScatterSet("catalog:big:", "prop.log", [Vector3.Zero], [], [new(2, 3, 4)]);
        var item = WorldCarryItem<WorldScatterSet>.Of(big, 0, cube);
        check("A copy's measures follow its own scale", Math.Abs(item.HalfX - .2) < 1e-6 && Math.Abs(item.HalfZ - .4) < 1e-6 &&
            Math.Abs(item.Height - .6) < 1e-6 && Math.Abs(item.Bottom + .3) < 1e-6 && Math.Abs(item.Reach - .4) < 1e-6 &&
            item.Root is null && item.Mass > 0 && item.Id == "catalog:big:0");
        var fern = new WorldScatterSet("catalog:fern:", "flora.fern", [Vector3.Zero], [], []);
        check("A plant is lifted with its clod of earth", WorldCarryItem<WorldScatterSet>.Of(fern, 0, cube).Root is not null);

        // The player stands at the origin looking along +Z, which the renderer mirrors.
        var logs = Logs("catalog:log:", new(0, .3f, -1.1f), new(0, .3f, -.7f), new(0, .3f, .7f));
        (WorldCarryItem<WorldScatterSet> Item, Vector3 Point)? Pick(WorldScatterSet set, (WorldScatterSet, int, Vector3)? pointer = null,
            Func<WorldCarryItem<WorldScatterSet>, Vector3, bool>? clear = null) =>
            WorldCarryChoice.Select([set], 0, 0, 0, 0, pointer, clear ?? ((_, _) => true));
        var near = Pick(logs);
        check("The nearest copy in front is chosen, at its closest side", near is { } n && n.Item.Index == 1 && Math.Abs(n.Point.Z + .6) < 1e-5);
        check("A blocked copy gives way to the next one", Pick(logs, clear: (one, _) => one.Index != 1)?.Item.Index == 0);
        check("Nothing is chosen when every way is blocked", Pick(logs, clear: (_, _) => false) is null);
        check("The pointer chooses its copy, even behind the player", Pick(logs, (logs, 2, new(0, .3f, .6f)))?.Item.Index == 2);
        check("A copy without a shape is not chosen",
            WorldCarryChoice.Select([fern, big], 0, 0, 0, 0, null, (_, _) => true) is null && WorldCarryChoice.Item(big, 0) is null);
        check("A set measures its own model once", logs.CarryShape is { } own && own.Min == cube.Min && own.Max == cube.Max &&
            ReferenceEquals(own, logs.CarryShape));
        check("A copy is measured from its set; a workshop copy is not",
            WorldCarryChoice.Item(logs, 1) is { Index: 1 } measured && Math.Abs(measured.HalfX - .1) < 1e-6 &&
            WorldCarryChoice.Item(Logs("workshop:log:", Vector3.Zero), 0) is null);
        var sight = WorldCarryChoice.Sight(1, 2, 3, new(1, 2.74f, -5));
        check("The way to an object starts at the player's eyes and ends just short of it", sight is { } s &&
            Vector3.Distance(s.Eye, new(1, 2.74f, -3)) < 1e-5 && Vector3.Distance(s.Direction, -Vector3.UnitZ) < 1e-5 && Math.Abs(s.Length - 1.96) < 1e-5);
        check("Nothing stands between the eyes and a point right at them", WorldCarryChoice.Sight(1, 2, 3, new(1, 2.74f, -3.03f)) is null);
        var solid = new WorldScatterSet("catalog:solid:", "prop.log", [Vector3.Zero], [], [],
            new ObstacleShape([Vector3.Zero, Vector3.UnitX, Vector3.UnitY]));
        check("Only scattered copies with a collision shape stand in the way",
            WorldCarryChoice.Blocks(solid, null) && !WorldCarryChoice.Blocks(logs, null));
        check("Placed objects that block stand in the way; bushes and the ground do not",
            WorldCarryChoice.Blocks(null, "prop.lantern") && WorldCarryChoice.Blocks(null, "prop.table") &&
            !WorldCarryChoice.Blocks(null, "scenery.bush") && !WorldCarryChoice.Blocks(null, null));
        check("Workshop copies are not lifted", Pick(Logs("workshop:log:", new Vector3(0, .3f, -.7f))) is null);
    }
}
