using System.Text.Json.Nodes;
using static Kit;

/// <summary>A carried scattered object is shared: one journal record per object, bare soil kept from the first uprooting.</summary>
internal static class RelocationIntegration
{
    internal const string Mushroom = "scenery:glb-flora.mushroom:7";

    /// <summary>The first session stands at (0, -12).</summary>
    internal static async Task VerifyAsync(Harness harness, Uri url, string carrier, string witness)
    {
        const string command = "/v1/game/command";
        JsonObject Move(double x, double z, JsonObject? hollow = null, string id = Mushroom)
        {
            var op = new JsonObject
            {
                ["action"] = "relocate", ["id"] = id, ["asset"] = "flora.mushroom", ["x"] = x, ["y"] = .4, ["z"] = z, ["rot"] = 1.25,
            };
            if (hollow is not null) op["hollow"] = hollow;
            return op;
        }
        JsonObject Hollow(double x, double radius) => new() { ["x"] = x, ["y"] = .31, ["z"] = -30, ["r"] = radius };

        Check(Str((await harness.Json(url, command, Move(1, -11, id: "placed:p1234"), carrier, 400))["error"]) == "id_asset_required",
            "Only scattered scenery can be relocated.");
        Check(Str((await harness.Json(url, command, Move(60, -11), carrier, 400))["error"]) == "too_far",
            "An object is put down next to the character.");
        Check(Str((await harness.Json(url, command, Move(1, -11, Hollow(4, 2)), carrier, 400))["error"]) == "hollow_invalid",
            "The bare patch is bounded by the largest root ball.");

        var since = (long)Num((await harness.Json(url, "/v1/game/events?since=0&wait=0", token: witness))["seq"]);
        var first = await harness.Json(url, command, Move(1, -11, Hollow(4, .09)), carrier);
        var second = await harness.Json(url, command, Move(2, -13, Hollow(9, .2)), carrier);
        Check(Num(second["revision"]) == Num(first["revision"]) + 1, "Each relocation is a new world revision.", second);

        var records = Arr((await harness.Json(url, "/v1/game/map"))["edits"]).Select(Obj)
            .Where(op => Str(op["kind"]) == "relocate").ToList();
        var record = records.Single();
        Check(Str(record["id"]) == Mushroom && Num(record["x"]) == 2 && Num(record["z"]) == -13 && Num(record["rot"]) == 1.25,
            "The map keeps one record with the latest position.", record);
        var bare = Obj(record["hollow"]);
        Check(Num(bare["x"]) == 4 && Num(bare["r"]) == .09 && Num(bare["at"]) > 1_700_000_000,
            "The bare patch stays where and when the plant first came out.", bare);

        var events = Arr((await harness.Json(url, $"/v1/game/events?since={since}&wait=0", token: witness))["events"]).Select(Obj);
        Check(events.Count(e => e["op"] is JsonObject op && Str(op["kind"]) == "relocate") == 2,
            "Other players receive each relocation.", events.ToArray());
    }
}
