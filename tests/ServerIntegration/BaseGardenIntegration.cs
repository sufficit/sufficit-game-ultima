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
        Console.WriteLine($"base garden: {placed.Count} objects, {edits.Count} edits");
    }

    private static async Task<string> StopAsync(Server server, string dir)
    {
        server.Dispose();
        await Task.Delay(300);
        return dir;
    }
}
