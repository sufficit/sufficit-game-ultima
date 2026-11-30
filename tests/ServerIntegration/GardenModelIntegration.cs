using System.Text.Json.Nodes;
using static Kit;

internal static class GardenModelIntegration
{
    private const string Tools = "/v1/game/garden/tools";

    public static Task<JsonObject> UpdateAsync(Harness harness, Uri url, string? token,
        string asset, string parameter, string operation, JsonNode? value, int expected = 200) =>
        harness.Json(url, Tools, new JsonObject {
            ["name"] = "customize_model",
            ["arguments"] = new JsonObject { ["asset"] = asset, ["parameter"] = parameter,
                ["operation"] = operation, ["value"] = value }
        }, token, expected);

    public static async Task VerifyAsync(Harness harness, Uri url, string token, JsonObject[] lamps)
    {
        await VerifySpatialToolsAsync(harness, url, token, lamps);
        await UpdateAsync(harness, url, null, "prop.lantern", "poleHeight", "add", 1, 401);
        var taller = await UpdateAsync(harness, url, token, "prop.lantern", "poleHeight", "add", 1);
        Check(Num(taller["applied"]) == 2, "The tool updates both placements.", taller);
        foreach (var lamp in lamps)
        {
            var updated = Placements(taller).Single(item => Same(item["uid"], lamp["uid"]));
            var expected = (JsonObject)lamp["parameters"]!.DeepClone();
            expected["poleHeight"] = Num(expected["poleHeight"]) + 1;
            Check(Same(updated["parameters"], expected) && Same(updated["x"], lamp["x"]) && Same(updated["z"], lamp["z"]),
                "Height changes without moving the lamp or changing its light.", updated);
        }

        var rejected = await UpdateAsync(harness, url, token, "prop.lantern", "poleHeight", "add", 1.5, 409);
        Check(Str(rejected["error"]) == "model_parameter_out_of_range" &&
            Same((await harness.Json(url, "/v1/game/map"))["placements"], Obj(taller["map"])["placements"]),
            "One target beyond its range rejects the whole batch.", rejected);

        var light = await harness.Json(url, "/v1/game/garden/decor", new JsonObject
        {
            ["actions"] = new JsonArray(lamps.Select(lamp => (JsonNode)new JsonObject
            {
                ["action"] = "customize", ["uid"] = lamp["uid"]!.DeepClone(),
                ["parameters"] = new JsonObject { ["lightLumens"] = 850, ["lightIntensity"] = 2 },
            }).ToArray()),
        }, token);
        Check(Num(light["applied"]) == 2, "Both mixed legacy patches are applied with explicit luminous flux.", light);
        var colored = await UpdateAsync(harness, url, token, "prop.lantern", "lightRgb", "set", "#2355FF");
        Check(Placements(colored).Where(p => Str(p["asset"]) == "prop.lantern").All(p =>
            Num(p["parameters"]?["lightLumens"]) == 850 && Num(p["parameters"]?["lightRgb"]) == 0x2355ff &&
            p["parameters"]?["lightIntensity"] is null), "Distinct light properties are persisted.", colored);

        await harness.Json(url, "/v1/game/garden/plants", new JsonObject
        {
            ["actions"] = new JsonArray(
                new JsonObject { ["action"] = "place", ["asset"] = "flora.pine", ["x"] = 3, ["z"] = -9, ["scale"] = 2 },
                new JsonObject { ["action"] = "place", ["asset"] = "flora.flowers", ["x"] = 5, ["z"] = -9 })
        }, token);
        await GardenToolReceiptIntegration.VerifyAsync(harness, url, token, Str(lamps[0]["uid"]));
        await VerifyActivationAsync(harness, url, token, lamps[0]);
        var discovery = Obj((await harness.Json(url, Tools, token: token))["models"]);
        Check(Str(discovery["flora.pine"]?["parameters"]?["heightM"]?["unit"]) == "m" &&
            Str(discovery["flora.flowers"]?["parameters"]?["tintRgb"]?["unit"]) == "sRGB24",
            "Placed models expose their declared properties.", discovery);
        var tree = await UpdateAsync(harness, url, token, "flora.pine", "heightM", "add", 1);
        Check(Num(Placements(tree).Single(p => Str(p["asset"]) == "flora.pine")["parameters"]?["heightM"]) == 15,
            "Relative height uses the existing placement scale.", tree);
        var flowers = await UpdateAsync(harness, url, token, "flora.flowers", "tintRgb", "set", "#A141FF");
        Check(Num(Placements(flowers).Single(p => Str(p["asset"]) == "flora.flowers")["parameters"]?["tintRgb"]) == 0xa141ff,
            "The same operation tints flowers.", flowers);
        await UpdateAsync(harness, url, token, "flora.flowers", "lightLumens", "set", 100, 400);
        await UpdateAsync(harness, url, token, "flora.flowers", "tintRgb", "add", 1, 400);
    }

    private static async Task VerifySpatialToolsAsync(Harness harness, Uri url, string token, JsonObject[] lamps)
    {
        Task<JsonObject> Inspect(JsonObject arguments, string? session, int status = 200) =>
            harness.Json(url, Tools, new JsonObject { ["name"] = "inspect_scene", ["arguments"] = arguments }, session, status);

        var target = lamps[0];
        var uid = Str(target["uid"]);
        var map = await harness.Json(url, "/v1/game/map");
        await Inspect(new JsonObject(), null, 401);
        await Inspect(new JsonObject { ["x"] = 1 }, token, 400);
        await Inspect(new JsonObject { ["x"] = 200, ["z"] = 200 }, token, 400);
        var scan = await Inspect(new JsonObject
        {
            ["asset"] = "prop.lantern", ["x"] = target["x"]!.DeepClone(), ["z"] = target["z"]!.DeepClone(), ["radius"] = 0.5,
        }, token);
        var instance = Obj(Arr(scan["instances"]).Single());
        Check(Str(instance["uid"]) == uid && Num(instance["distance"]) == 0 &&
            Num(instance["parameters"]?["poleHeight"]) == 2 && scan["player"]?["yaw"] is not null &&
            Same(scan["revision"], map["revision"]) &&
            Same((await harness.Json(url, "/v1/game/map"))["revision"], map["revision"]),
            "A scoped inspection reports effective parameters without writing to the world.", scan);

        var arguments = new JsonObject { ["asset"] = "prop.lantern", ["uid"] = uid, ["parameter"] = "rotationY",
            ["operation"] = "set", ["value"] = 0.75 };
        var updated = await harness.Json(url, Tools, new JsonObject { ["name"] = "customize_model", ["arguments"] = arguments }, token);
        Check(Num(updated["applied"]) == 1 && Num(Placements(updated).Single(item => Str(item["uid"]) == uid)["parameters"]?["rotationY"]) == .75 &&
            Same(Placements(updated).Single(item => Same(item["uid"], lamps[1]["uid"]))["parameters"], lamps[1]["parameters"]),
            "A UID-scoped edit changes only the requested instance.", updated);
        lamps[0] = Placements(updated).Single(item => Str(item["uid"]) == uid);
        arguments = (JsonObject)arguments.DeepClone();
        arguments["uid"] = "missing";
        await harness.Json(url, Tools, new JsonObject { ["name"] = "customize_model", ["arguments"] = arguments }, token, 404);
    }

    private static async Task VerifyActivationAsync(Harness harness, Uri url, string token, JsonObject lamp)
    {
        var models = Obj((await harness.Json(url, Tools, token: token))["models"]);
        var model = Obj(models["prop.lantern"]);
        Check(Arr(model["actions"]).Select(Str).SequenceEqual(["turn_on", "turn_off"]) &&
            Num(model["parameters"]?["activationDistance"]?["default"]) == 0 &&
            Num(model["parameters"]?["lightEnabled"]?["default"]) == 1, "The lantern advertises its controls.", model);

        var uid = Str(lamp["uid"]);
        var request = "/v1/game/garden/decor";
        Task<JsonObject> Apply(JsonObject action, int status = 200) => harness.Json(url, request,
            new JsonObject { ["actions"] = new JsonArray(action) }, token, status);
        JsonNode? ReadLamp(JsonObject reply) => Placements(reply).Single(p => Str(p["uid"]) == uid)["parameters"];

        await Apply(new JsonObject { ["action"] = "customize", ["uid"] = uid,
            ["parameters"] = new JsonObject { ["activationDistance"] = 40.1 } }, 400);
        var configured = await Apply(new JsonObject { ["action"] = "customize", ["uid"] = uid,
            ["parameters"] = new JsonObject { ["activationDistance"] = 5.5 } });
        var expected = (JsonObject)ReadLamp(configured)!.DeepClone();
        Check(Num(expected["activationDistance"]) == 5.5, "The sensor distance is persisted.", configured);

        var off = await Apply(new JsonObject { ["action"] = "turn_off", ["uid"] = uid });
        expected["lightEnabled"] = 0;
        Check(Same(ReadLamp(off), expected), "Turning the lamp off preserves its other settings.", off);
        var on = await Apply(new JsonObject { ["action"] = "turn_on", ["uid"] = uid });
        expected["lightEnabled"] = 1;
        Check(Same(ReadLamp(on), expected), "Turning the lamp on re-arms the same sensor.", on);

        var tree = Placements(on).Single(p => Str(p["asset"]) == "flora.pine");
        await harness.Json(url, "/v1/game/garden/edits", new JsonObject { ["actions"] = new JsonArray(
            new JsonObject { ["action"] = "turn_off", ["uid"] = Str(tree["uid"]) }) }, token, 400);
        await Apply(new JsonObject { ["action"] = "turn_off", ["uid"] = uid, ["parameters"] = new JsonObject() }, 400);
        await VerifySwitchInteractionAsync(harness, url, lamp, tree, expected);
    }

    private static async Task VerifySwitchInteractionAsync(Harness harness, Uri url, JsonObject lamp, JsonObject other, JsonObject expected)
    {
        const string command = "/v1/game/command";
        var uid = Str(lamp["uid"]);
        var visitor = await harness.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = "Lamp visitor" });
        var token = Str(visitor["token"]);
        var interact = new JsonObject { ["action"] = "interact", ["uid"] = uid };
        var far = await harness.Json(url, command, interact, token, 409);
        Check(Str(far["error"]) == "too_far", "An avatar out of reach cannot toggle the lamp.", far);
        await harness.Json(url, command, new JsonObject { ["action"] = "pose", ["x"] = Num(lamp["x"]) + 2,
            ["z"] = Num(lamp["z"]) }, token);
        await harness.Json(url, command, new JsonObject { ["action"] = "interact", ["uid"] = Str(other["uid"]) }, token, 404);
        await harness.Json(url, command, interact, expect: 401);

        var switched = await harness.Json(url, command, interact, token);
        var map = await harness.Json(url, "/v1/game/map");
        var saved = Arr(map["placements"]).Select(Obj).Single(p => Str(p["uid"]) == uid);
        expected["lightEnabled"] = 0;
        Check(Str(switched["lightEnabled"]) == "false" && Same(saved["parameters"], expected),
            "The physical switch disables the sensor while preserving all other settings.", saved);
        var again = await harness.Json(url, command, interact, token);
        Check(Str(again["lightEnabled"]) == "true", "Pressing again re-arms the sensor.", again);
    }

    private static IEnumerable<JsonObject> Placements(JsonObject reply) => Arr(Obj(reply["map"])["placements"]).Select(Obj);
}
