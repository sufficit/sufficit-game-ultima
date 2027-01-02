using System.Numerics;
using System.Text.Json;
using Ultima.Terrain;

internal static class WorldScattersChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A pyramid one metre high; the fixed radius makes one circle per copy.
        Vector3 a = new(-.5f, 0, -.5f), b = new(.5f, 0, -.5f), c = new(0, 0, .5f), top = new(0, 1, 0);
        var shape = new ObstacleShape([a, b, top, b, c, top, c, a, top]);
        WorldScatterSet Planted(string prefix, params Vector3[] places) => new(prefix, "prop.log", places, [], [], shape, .5);

        using var carve = JsonDocument.Parse("""[{"kind":"carve","x":10,"z":10,"r":2,"y0":-3,"y1":-1}]""");
        var edits = new WorldEditJournal();
        edits.Replace(carve.RootElement);
        static double Flat(double x, double z) => 0;

        var scatters = new WorldScatters<WorldScatterSet>();
        var obstacles = new PlayerObstacles();
        int Blocking(WorldScatterSet? carriedSet = null, int carried = -1)
        {
            obstacles.Clear();
            scatters.AddTo(obstacles, carriedSet, carried);
            return obstacles.Count;
        }

        // Renderer axes: the second log stands at engine z 10, inside the excavation.
        var logs = Planted("log:", new(0, 0, 0), new(10, 0, -10), new(20, 0, 0));
        scatters.Relocations["log:0"] = (new(5, 0, 0), Quaternion.Identity);
        scatters.Add(logs, Flat, edits);
        check("Copies planted after the map start where the players left them",
            logs.IsMoved(0) && logs.Translation(0) == new Vector3(5, 0, 0) && !logs.IsMoved(2));
        check("A copy inside an excavation is gone and does not block",
            scatters.Count == 3 && scatters.Hidden == 1 && !logs.IsShown(1) && Blocking() == 2);

        scatters.Collected.Add("log:2");
        scatters.Refresh(Flat, edits);
        check("A collected copy is gone from the garden's list", scatters.Hidden == 2 && !logs.IsShown(2) && Blocking() == 1);

        scatters.Relocate("log:1", new(10, 0, -10.5f), Quaternion.Identity);
        scatters.Refresh(Flat, edits);
        check("A copy put down over an excavation stays", logs.IsShown(1) && scatters.Hidden == 1 && Blocking() == 2);

        var stones = Planted("stone:", new(30, 0, 0), new(40, 0, 0));
        scatters.Add(stones, Flat, edits);
        scatters.Relocate("stone:1", new(45, 0, 0), Quaternion.Identity);
        check("A record moves only the copy with its id",
            stones.IsMoved(1) && !stones.IsMoved(0) && logs.Translation(1) == new Vector3(10, 0, -10.5f));
        check("Only the carried copy of its own set stops blocking", Blocking() == 4 && Blocking(stones, 0) == 3);

        var surface = new TerrainSurface(flatHeight: 0);
        var copies = WorldScatterCopies.Plant("instances", "glb-flora.fern", [40, 1, 1.2, double.NaN, double.NaN, 0, double.NaN], surface, 0, 0);
        var none = WorldScatterCopies.Plant("instances", "glb-flora.fern", [0, 1, 1.2, double.NaN, double.NaN, 0, double.NaN], surface, 0, 0);
        var planted = new WorldScatters<WorldScatterSet>();
        check("No first copy is reported before planting", planted.FirstJson() == "{}");
        WorldScatterSet Ferns(WorldScatterCopies of) => new("fern:", "flora.fern", of.Translations, of.Rotations, of.Scales);
        planted.Add("flora.fern", copies, Ferns(copies), Flat, edits);
        if (none.Count == 0) planted.Add("flora.none", none, Ferns(none), Flat, edits);
        planted.Relocate("fern:0", new(90, 0, 0), Quaternion.Identity);
        using var first = JsonDocument.Parse(planted.FirstJson());
        var reported = first.RootElement.EnumerateObject().ToArray();
        check("Only models with copies report a first copy", copies.Count > 0 && reported.Length == 1 && reported[0].Name == "flora.fern");
        var values = reported[0].Value.EnumerateArray().Select(value => value.GetDouble()).ToArray();
        check("The first copy is reported as planned, even after it moved", values.Length == copies.First.Length &&
            values.Zip(copies.First).All(pair => Math.Abs(pair.First - pair.Second) < 1e-5));
    }
}
