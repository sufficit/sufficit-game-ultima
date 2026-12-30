using System.Numerics;
using System.Text.Json;
using Ultima.Terrain;

// The records of moved copies are read and applied with no scene, page or graphics card.
internal static class WorldRelocationChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var records = WorldRelocation.ReadAll("""
            [{"kind":"carve","id":"log:9","x":1,"y":1,"z":1},
             {"kind":"relocate","id":"log:0","x":4,"y":1,"z":6,"rot":0.5,"hollow":{"x":1,"y":2,"z":3,"r":0.4,"at":7}},
             {"kind":"relocate","x":1,"y":1,"z":1},
             {"kind":"relocate","id":"log:2","x":1,"z":1},
             {"kind":"relocate","id":"log:1","x":8,"y":0,"z":2,"hollow":{"x":1}},
             7]
            """);
        check("Only relocations with an id and a full place are read, in the server's order",
            string.Join(',', records.Select(record => record.Id)) == "log:0,log:1");
        check("A record keeps its place, its turn and the soil it left, whose time comes in seconds",
            records[0] is { X: 4, Y: 1, Z: 6, Yaw: .5 } && records[0].Hollow == new WorldRootHollow(1, 2, 3, .4, 7000));
        check("A record without a turn faces forward, and incomplete soil is left out", records[1] is { Yaw: 0, Hollow: null });
        check("A map without relocations, or that is not a list, moves nothing",
            WorldRelocation.ReadAll("[]").Count == 0 && WorldRelocation.ReadAll("""{"kind":"relocate"}""").Count == 0);

        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var logs = new WorldScatterSet("log:", "prop.log", [new(0, 0, 0), new(20, 0, 0)], [], [],
            new ObstacleShape([a, b, top, b, c, top, c, a, top]), .5);
        var scatters = new WorldScatters<WorldScatterSet>();
        scatters.Add(logs, static (x, z) => 0, new WorldEditJournal());

        scatters.Record(records[0], null);
        check("A record moves its copy to the engine place, in renderer axes",
            logs.IsMoved(0) && logs.Translation(0) == new Vector3(4, 1, -6) && !logs.IsMoved(1));
        scatters.Record(records[1], "log:1");
        check("The copy in the player's hands stays there, with its new place remembered",
            !logs.IsMoved(1) && scatters.Relocations["log:1"].Translation == new Vector3(8, 0, -2));
    }
}
