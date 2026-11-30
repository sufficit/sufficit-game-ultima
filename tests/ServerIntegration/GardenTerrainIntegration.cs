using System.Text.Json.Nodes;
using static Kit;

internal static class GardenTerrainIntegration
{
    internal const string LightingRequest = "preciso que vc crie alguns postes de iluminação ao longo do caminho";

    internal static async Task VerifyAsync(Harness harness, Uri url, string token)
    {
        const string garden = "/v1/game/garden";
        Task<JsonObject> Inspect() => harness.Json(url, garden + "/tools", new JsonObject
        {
            ["name"] = "inspect_scene",
            ["arguments"] = new JsonObject { ["x"] = 0, ["z"] = -12, ["radius"] = 18 },
        }, token);

        var before = await Inspect();
        var terrain = Obj(before["terrain"]);
        var path = Arr(terrain["mainPath"]?["points"]).Select(Obj).ToArray();
        Check(path.Length >= 5 && path.Any(point => Str(point["material"]) == "Terra") &&
            path.All(point => Arr(point["sides"]).Count == 2), "The procedural trail and both sides are observed.", terrain);
        var height = Num(Arr(terrain["samples"])[0]?["y"]);
        var preview = await harness.Json(url, garden + "/dialog", new JsonObject
        {
            ["message"] = LightingRequest, ["preview"] = true,
        }, token);
        Check(Arr(preview["actions"]).Count == 2 &&
            Same(before["revision"], (await harness.Json(url, "/v1/game/map"))["revision"]),
            "The hosted model receives the trail and proposes lighting without applying it.", preview);

        await harness.Json(url, garden + "/terrain", new JsonObject { ["actions"] = new JsonArray(
            new JsonObject { ["action"] = "paint", ["mat"] = "sand", ["x"] = 0, ["z"] = -12, ["r"] = 1 },
            new JsonObject { ["action"] = "sculpt", ["dh"] = 0.5, ["x"] = 0, ["z"] = -12, ["r"] = 1 }) }, token);
        var after = await Inspect();
        var current = Arr(after["terrain"]?["samples"])[0];
        var edits = Arr(after["terrain"]?["surfaceEdits"]).Select(Obj).ToArray();
        Check(Str(current?["material"]) == "Areia" && Math.Abs(Num(current?["y"]) - height - 0.5) < 0.015 &&
            edits.Any(edit => Str(edit["kind"]) == "paint" && Str(edit["mat"]) == "sand") &&
            edits.Any(edit => Str(edit["kind"]) == "sculpt" && Num(edit["dh"]) == 0.5) &&
            edits.All(edit => edit["owner"] is null && edit["by"] is null) &&
            Same(after["revision"], (await harness.Json(url, "/v1/game/map"))["revision"]),
            "Inspection reports the applied material and height changes without exposing edit authors.", after);
    }
}
