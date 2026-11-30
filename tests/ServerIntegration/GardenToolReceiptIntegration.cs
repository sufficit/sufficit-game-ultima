using System.Text.Json.Nodes;
using System.Text.Json;
using static Kit;

internal static class GardenToolReceiptIntegration
{
    private const string Tools = "/v1/game/garden/tools";

    internal static async Task VerifyAsync(Harness harness, Uri url, string token, string uid)
    {
        using var fixture = JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "turn-acceptance.v1.json")));
        var invalid = fixture.RootElement.GetProperty("rejectToolWithoutMutation");
        var lost = fixture.RootElement.GetProperty("replayAfterLostReceipt");
        var amount = lost.GetProperty("amount").GetInt32();
        var map = await harness.Json(url, "/v1/game/map");
        var before = LampValue(map);
        var request = new JsonObject
        {
            ["name"] = "customize_model",
            ["operationId"] = Guid.NewGuid().ToString(),
            ["arguments"] = new JsonObject
            {
                ["asset"] = "prop.lantern", ["uid"] = uid, ["parameter"] = "lightLumens",
                ["operation"] = "add", ["value"] = amount,
            },
        };
        var receipt = await harness.Json(url, Tools, request, token);
        Check(Num(receipt["applied"]) == 1 &&
            LampValue(Obj(receipt["map"])) == before + amount &&
            Num(Arr(receipt["operations"]).Single()?["parameters"]?["lightLumens"]) == before + amount,
            "The edit receipt contains the committed value.", receipt);

        var replay = await harness.Json(url, Tools, request, token);
        Check(Same(replay["revision"], receipt["revision"]) && Same(replay["operations"], receipt["operations"]) &&
            LampValue(Obj(replay["map"])) == before + amount,
            "Resending the same relative edit returns its original receipt without adding twice.", replay);

        var changedRequest = (JsonObject)request.DeepClone();
        changedRequest["arguments"]!["value"] = 100;
        var conflict = await harness.Json(url, Tools, changedRequest, token, 409);
        Check(Str(conflict["error"]) == "garden_operation_conflict", "The same ID cannot authorize a different edit.", conflict);

        changedRequest["operationId"] = Guid.NewGuid().ToString();
        changedRequest["arguments"]!["value"] = invalid.GetProperty("amount").GetInt32();
        var rejected = await harness.Json(url, Tools, changedRequest, token, 409);
        var after = await harness.Json(url, "/v1/game/map");
        Check(Str(rejected["error"]) == invalid.GetProperty("code").GetString() &&
            Same(after["revision"], receipt["revision"]) && LampValue(after) == before + amount,
            "Rejecting a value preserves the authoritative revision and lamp power.", rejected);

        const string edits = "/v1/game/garden/edits";
        var plan = new JsonObject
        {
            ["operationId"] = Guid.NewGuid().ToString(),
            ["actions"] = new JsonArray(new JsonObject
            {
                ["action"] = "customize", ["uid"] = uid, ["parameters"] = new JsonObject { ["lightLumens"] = before },
            }),
        };
        var appliedPlan = await harness.Json(url, edits, plan, token);
        var replayedPlan = await harness.Json(url, edits, plan, token);
        Check(Num(appliedPlan["applied"]) == 1 && Same(appliedPlan["revision"], replayedPlan["revision"]) &&
            LampValue(Obj(replayedPlan["map"])) == before,
            "A confirmed plan uses the same replay protection as a property edit.", replayedPlan);

        var oldReplay = await harness.Json(url, Tools, request, token);
        Check(Same(oldReplay["operations"], receipt["operations"]) && LampValue(Obj(oldReplay["map"])) == before,
            "An old receipt includes the original operation and the latest map.", oldReplay);

        double LampValue(JsonObject state) =>
            Num(Arr(state["placements"]).Single(item => Str(item?["uid"]) == uid)?["parameters"]?["lightLumens"]);
    }
}
