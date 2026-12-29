using System.Text.Json.Nodes;
using static Kit;

/// <summary>A new world starts with the base garden once; a restart keeps it and "off" starts empty.</summary>
internal static class BaseGardenIntegration
{
    internal static async Task RunAsync(Harness harness, string root)
    {
        var settings = new Dictionary<string, string?> { ["ULTIMA_BASE_GARDEN"] = "on" };
        var dir = harness.TempDir();
        var server = await harness.Boot(dir, settings);
        var map = await harness.Json(server.Url, "/v1/game/map");
        var placed = Arr(map["placements"]).Select(Obj).ToList();
        var edits = Arr(map["edits"]).Select(Obj).ToList();
        var ponds = edits.Where(op => Str(op["mat"]) == "water").ToList();
        Check(ponds.Count == 2 && edits.Count(op => Str(op["kind"]) == "carve") == 2, "The garden has two excavated ponds.");
        Check(edits.Count(op => op["clear"] is not null) == 1, "The garden clears the scattered scenery.");
        string[] models = ["prop.moon-gate", "prop.gate-pier", "prop.pagoda", "prop.stone-lantern", "flora.peach", "flora.persimmon", "flora.lotus", "flora.ipe-yellow", "flora.ipe-pink",
            "fauna.koi", "fauna.crane", "fauna.deer"];
        Check(placed.Select(item => Str(item["asset"])).ToHashSet().SetEquals(models), "The garden uses only its own models.");

        double Distance(JsonObject a, JsonObject b) => double.Hypot(Num(a["x"]) - Num(b["x"]), Num(a["z"]) - Num(b["z"]));
        foreach (var item in placed)
        {
            var asset = Str(item["asset"]);
            Check(asset == "prop.lantern" || File.Exists(Path.Combine(root, "assets/glb", asset + ".glb")), "Every model is packaged.", asset);
            var inside = ponds.Any(pond => Distance(item, pond) < Num(pond["r"]));
            Check(inside == (asset is "fauna.koi" or "flora.lotus"), "Only koi and lotus are in the water.", item);
            Check(double.Hypot(Num(item["x"]), Num(item["z"]) + 14) <= 40, "Everything is inside the garden the Guardian edits.", item);
            // A koi swims 0.75 m around its place.
            if (asset == "fauna.koi")
                Check(ponds.Any(pond => Distance(item, pond) + 1.2 < Num(pond["r"])), "Koi keep clear of the shore.", item);
        }
        Check(placed.Select(item => Str(item["uid"])).Distinct().Count() == placed.Count, "Every object has its own id.");

        server = await harness.Boot(await StopAsync(server, dir), settings);
        var again = await harness.Json(server.Url, "/v1/game/map");
        foreach (var key in new[] { "revision", "edits", "placements" })
            Check(Same(map[key], again[key]), "A restart keeps the garden and does not plant it twice.", key);

        var empty = await harness.Boot(harness.TempDir());
        Check(Arr((await harness.Json(empty.Url, "/v1/game/map"))["placements"]).Count == 0, "The garden can be turned off.");
        await ReplaceAsync(harness, placed.Count, edits.Count);
        Console.WriteLine($"base garden: {placed.Count} objects, {edits.Count} edits");
    }

    /// <summary>"replace" clears only the garden's area of a changed world, once, and keeps later changes.</summary>
    private static async Task ReplaceAsync(Harness harness, int objects, int surfaces)
    {
        const string world = """
            {"opSeq":9,"revision":20,"tiles":{"5,-5":{"type":"water","by":"A","at":1,"rev":2},"20,20":{"type":"rock","by":"A","at":1,"rev":2}},"jobs":[],
             "edits":[{"kind":"carve","x":10,"z":10,"r":5,"y0":-3,"y1":2,"by":"A","at":1,"rev":3},{"kind":"paint","x":-40,"z":-40,"r":7,"mat":"rock","by":"A","at":1,"rev":4}],
             "placements":[{"uid":"near","asset":"prop.lantern","x":10,"y":0,"z":-5,"rot":0,"scale":1,"by":"A","at":1},{"uid":"far","asset":"flora.pine","x":60,"y":0,"z":0,"rot":0,"scale":1,"by":"A","at":1}]}
            """;
        var dir = harness.TempDir();
        Directory.CreateDirectory(Path.Combine(dir, "world"));
        await File.WriteAllTextAsync(Path.Combine(dir, "world", "world.snapshot.json"), world);

        var server = await harness.Boot(dir, new() { ["ULTIMA_BASE_GARDEN"] = "on" });
        var before = await harness.Json(server.Url, "/v1/game/map");
        Check(Arr(before["placements"]).Count == 2 && Arr(before["edits"]).Count == 2, "A changed world is kept without \"replace\".");

        var replace = new Dictionary<string, string?> { ["ULTIMA_BASE_GARDEN"] = "replace" };
        server = await harness.Boot(await StopAsync(server, dir), replace);
        var map = await harness.Json(server.Url, "/v1/game/map");
        var uids = Arr(map["placements"]).Select(item => Str(Obj(item)["uid"])).ToList();
        Check(uids.Contains("far") && !uids.Contains("near") && uids.Count == objects + 1, "Only objects in the garden's area are replaced.", uids.Count);
        var kept = Arr(map["edits"]).Select(Obj).ToList();
        Check(kept.Count == surfaces + 1 && kept.Any(op => Num(op["x"]) == -40) && !kept.Any(op => Num(op["x"]) == 10 && Num(op["z"]) == 10),
            "Only terrain edits in the garden's area are replaced.", kept.Count);
        Check(Obj(map["tiles"]).Count == 1 && Obj(map["tiles"]).ContainsKey("20,20"), "Only tiles in the garden's area are replaced.");
        Check(Num(map["revision"]) > 20, "The revision moves on.");

        var session = await harness.Json(server.Url, "/v1/game/sessions", new JsonObject { ["name"] = "Ana" });
        await harness.Json(server.Url, "/v1/game/garden/edits", new JsonObject
        {
            ["actions"] = new JsonArray(new JsonObject { ["action"] = "place", ["asset"] = "flora.pine", ["x"] = 3, ["z"] = 3 }),
        }, Str(session["token"]));
        map = await harness.Json(server.Url, "/v1/game/map");
        server = await harness.Boot(await StopAsync(server, dir), replace);
        var again = await harness.Json(server.Url, "/v1/game/map");
        foreach (var key in new[] { "revision", "edits", "placements", "tiles" })
            Check(Same(map[key], again[key]), "The area is replaced only once.", key);
    }

    private static async Task<string> StopAsync(Server server, string dir)
    {
        server.Dispose();
        await Task.Delay(300);
        return dir;
    }
}
