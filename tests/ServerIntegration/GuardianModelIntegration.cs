using System.Security.Cryptography;
using System.Text.Json.Nodes;
using static Kit;

/// <summary>
/// Creates and reshapes a model through the real Sculta MCP server. ULTIMA_SCULTA_MCP must hold the path of
/// sculta-mcp.mjs; without it only the unconfigured behaviour is verified.
/// </summary>
internal static class GuardianModelIntegration
{
    private const string Tools = "/v1/game/garden/tools", Command = "/v1/game/command", Dialog = "/v1/game/garden/dialog";
    private const string HostedCreate = "crie um barril", HostedTaller = "deixe o barril 50 cm mais alto";

    internal static async Task RunAsync(Harness harness)
    {
        var barrel = new JsonObject
        {
            ["name"] = "barril",
            ["parts"] = new JsonArray(Part("barrel", .7, .9, 0, "#8B5A2B", "wood"), Part("ring", .7, .05, .2, "#55565A", "metal")),
        };
        using (var off = await harness.Boot(harness.TempDir(), new() { ["ULTIMA_SCULTA_MCP"] = "" }))
        {
            var visitor = await JoinAsync(harness, off.Url, "Visitante", near: true);
            Check(!(await harness.Json(off.Url, Tools, token: visitor)).ContainsKey("editableModels"), "The workshop is hidden when unconfigured.");
            await harness.Json(off.Url, Tools, Request("create_model", barrel), visitor, 400);
        }

        var script = Environment.GetEnvironmentVariable("ULTIMA_SCULTA_MCP");
        if (string.IsNullOrWhiteSpace(script))
        {
            Console.WriteLine("SKIPPED guardian-models build checks: ULTIMA_SCULTA_MCP is not set.");
            return;
        }

        await HostedAsync(harness, script);
        var dir = harness.TempDir();
        var settings = new Dictionary<string, string?> { ["ULTIMA_SCULTA_MCP"] = script };
        string id, sha;
        using (var server = await harness.Boot(dir, settings))
        {
            var url = server.Url;
            var token = await JoinAsync(harness, url, "Construtor", near: true);
            var observer = await JoinAsync(harness, url, "Observador", near: false);
            Check(Arr((await harness.Json(url, Tools, token: token))["editableModels"]).Count == 0, "A new world has no editable models.");
            var far = await harness.Json(url, Tools, Request("create_model", barrel), observer, 409);
            Check(Str(far["error"]) == "guardian_out_of_reach", "Only a player near the Guardian can build.", far);

            var create = Request("create_model", barrel);
            var made = await harness.Json(url, Tools, create, token);
            id = Str(made["model"]?["asset"]);
            Check(id == "guardian.barril" && Num(made["model"]?["height"]) == .9, "The model is created with the requested size.", made["model"]);
            Check(PlacedCount(Obj(made["map"]), id) == 1, "The model is placed in the world.", made["operations"]);
            var replay = await harness.Json(url, Tools, create, token);
            Check(PlacedCount(Obj(replay["map"]), id) == 1, "Repeating the request does not build twice.", replay["operations"]);
            var before = await AssetAsync(harness, url, id);
            await VerifyFileAsync(url, before);

            var taller = await harness.Json(url, Tools, Request("reshape_model", new JsonObject
                { ["asset"] = id, ["dimension"] = "height", ["operation"] = "add", ["value"] = .5 }), token);
            Check(Num(taller["model"]?["height"]) == 1.4 && Num(taller["model"]?["width"]) == .7,
                "Only the height changes.", taller["model"]);
            var after = await AssetAsync(harness, url, id);
            sha = Str(after["sha256"]);
            Check(sha != Str(before["sha256"]) && Num(after["scaleM"]) == 1.4 && PlacedCount(Obj(taller["map"]), id) == 1,
                "The same model id now has a new file.", after);
            await VerifyFileAsync(url, after);
            var events = (await harness.Json(url, "/v1/game/events?since=0&wait=0", token: observer)).ToJsonString();
            Check(events.Split("\"asset_updated\"").Length == 3, "Other players hear about the creation and the change.", events);

            var huge = await harness.Json(url, Tools, Request("reshape_model", new JsonObject
                { ["asset"] = id, ["dimension"] = "height", ["operation"] = "set", ["value"] = 50 }), token, 409);
            Check(Str(huge["error"]) == "model_parameter_out_of_range", "An oversized model is refused.", huge);
            var injected = (JsonObject)barrel.DeepClone();
            injected["parts"]![0]!["shape"] = "load(\"x\")";
            await harness.Json(url, Tools, Request("create_model", injected), token, 400);
            await harness.Json(url, Tools, Request("reshape_model", new JsonObject
                { ["asset"] = "prop.lantern", ["dimension"] = "height", ["operation"] = "set", ["value"] = 1 }), token, 404);
            Check(Str((await AssetAsync(harness, url, id))["sha256"]) == sha, "Refused edits keep the model.");
        }

        using var restarted = await harness.Boot(dir, settings);
        var back = await JoinAsync(harness, restarted.Url, "Construtor", near: true);
        var kept = Arr((await harness.Json(restarted.Url, Tools, token: back))["editableModels"]);
        Check(kept.Count == 1 && Num(kept[0]?["height"]) == 1.4, "The editable source survives a restart.", kept);
        Check(PlacedCount(await harness.Json(restarted.Url, "/v1/game/map"), id) == 1, "The placement survives a restart.");
    }

    // Answers of the simulated provider. The first creation is invalid, so the server must ask for a repair.
    internal static JsonObject? HostedPlan(string said, JsonNode request)
    {
        if (said is not (HostedCreate or HostedTaller)) return null;
        var prompt = Str(request["messages"]?[0]?["content"]);
        var offered = request["tools"]?[0]?["function"]?["parameters"]?["properties"]?["model"] is not null;
        Require(offered == prompt.Contains("Modelos editáveis:", StringComparison.Ordinal), "The model schema and its instructions go together.");
        JsonObject model;
        if (said == HostedTaller)
        {
            Require(prompt.Contains("guardian.barril", StringComparison.Ordinal), "The hosted model sees the editable model.");
            model = new() { ["asset"] = "guardian.barril", ["dimension"] = "height", ["operation"] = "add", ["value"] = .5 };
        }
        else
        {
            var repaired = prompt.Contains("invalid_model_parts", StringComparison.Ordinal);
            model = new() { ["name"] = "barril", ["parts"] = new JsonArray(Part("barrel", .7, repaired ? .9 : 90, 0, "#8B5A2B", "wood")) };
        }
        return new() { ["reply"] = "Proponho este barril.", ["actions"] = new JsonArray(), ["model"] = model };
    }

    private static async Task HostedAsync(Harness harness, string script)
    {
        using var provider = new Provider();
        using var server = await harness.Boot(harness.TempDir(), new(provider.Settings) { ["ULTIMA_SCULTA_MCP"] = script });
        var url = server.Url;
        var token = await JoinAsync(harness, url, "Conversador", near: true);
        await harness.Json(url, Dialog, new JsonObject { ["message"] = HostedCreate }, token, 422);

        var proposal = await harness.Json(url, Dialog, new JsonObject { ["message"] = HostedCreate, ["preview"] = true }, token);
        Check(Num(proposal["applied"]) == 0 && Num(proposal["model"]?["parts"]?[0]?["height"]) == .9,
            "The hosted AI repairs and proposes a model.", proposal);
        Check(PlacedCount(await harness.Json(url, "/v1/game/map"), "guardian.barril") == 0, "A proposal builds nothing.");
        var made = await harness.Json(url, Tools, Request("create_model", Obj(proposal["model"])), token);
        Check(Str(made["model"]?["asset"]) == "guardian.barril", "The confirmed proposal is built.", made["model"]);

        var taller = await harness.Json(url, Dialog, new JsonObject { ["message"] = HostedTaller, ["preview"] = true }, token);
        var reshaped = await harness.Json(url, Tools, Request("reshape_model", Obj(taller["model"])), token);
        Check(Num(reshaped["model"]?["height"]) == 1.4, "The hosted AI makes the same model taller.", reshaped["model"]);
        Check(provider.Failures.Length == 0, string.Join("; ", provider.Failures));
    }

    private static JsonObject Part(string shape, double width, double height, double y, string color, string material) => new()
    {
        ["shape"] = shape, ["width"] = width, ["height"] = height, ["depth"] = width, ["y"] = y,
        ["color"] = color, ["material"] = material,
    };

    private static JsonObject Request(string name, JsonObject arguments) => new()
    {
        ["name"] = name, ["operationId"] = Guid.NewGuid().ToString(), ["arguments"] = arguments.DeepClone(),
    };

    private static async Task<string> JoinAsync(Harness harness, Uri url, string name, bool near)
    {
        var token = Str((await harness.Json(url, "/v1/game/sessions", new JsonObject { ["name"] = name }))["token"]);
        if (near) await harness.Json(url, Command, new JsonObject { ["action"] = "pose", ["x"] = 0, ["z"] = -12 }, token);
        return token;
    }

    private static int PlacedCount(JsonObject map, string id) => Arr(map["placements"]).Count(p => Str(p?["asset"]) == id);

    private static async Task<JsonObject> AssetAsync(Harness harness, Uri url, string id) =>
        Arr((await harness.Json(url, "/v1/assets"))["assets"]).Select(Obj).Single(asset => Str(asset["id"]) == id);

    private static async Task VerifyFileAsync(Uri url, JsonObject asset)
    {
        using var http = new HttpClient();
        var bytes = await http.GetByteArrayAsync(new Uri(url, "/v1/assets/" + Str(asset["file"])));
        Check(Convert.ToHexStringLower(SHA256.HashData(bytes)) == Str(asset["sha256"]), "The served GLB matches the catalog hash.", asset);
    }
}
