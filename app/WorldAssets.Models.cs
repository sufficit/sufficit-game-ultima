using System.Security.Cryptography;
using System.Text.Json.Nodes;

namespace Ultima.Server;

/// <summary>
/// Guardian model workshop: creates a model from a recipe, or reshapes one it created, while the game runs.
/// The catalog entry keeps the recipe beside the GLB. A reshape keeps the id and changes the SHA-256, which
/// tells every client to replace the loaded model.
/// </summary>
sealed partial class WorldAssets
{
    internal const string GuardianPrefix = "guardian.";
    private const string CreateModelTool = "create_model", ReshapeModelTool = "reshape_model";
    private readonly ScultaClient? _sculta = ScultaClient.FromEnvironment(log);
    private readonly SemaphoreSlim _modelGate = new(1);

    /// <summary>Models the Guardian can reshape, newest last, or null when Sculta is not configured.</summary>
    public JsonArray? EditableModels()
    {
        if (_sculta is null) return null;
        lock (_lock)
            return J.Arr(AssetsOf(LoadCatalog()).OfType<JsonObject>()
                .Select(entry => (Entry: entry, Recipe: ModelRecipe.Read(entry["recipe"])))
                .Where(item => item.Recipe is not null).TakeLast(6)
                .Select(item => (JsonNode?)Describe(J.Str(item.Entry["id"]), item.Recipe!)));
    }

    public async Task<(int, JsonObject)> GardenToolAsync(string? token, JsonObject data, CancellationToken cancellation)
    {
        var name = J.Str(data["name"]);
        if (name is not (CreateModelTool or ReshapeModelTool)) return game.GardenTool(token, data);
        if (_sculta is null) return (400, J.Err("model_workshop_unavailable"));
        if (data["arguments"] is not JsonObject arguments) return (400, J.Err("invalid_tool_arguments"));

        // One build at a time: it bounds the cost and makes each reshape start from the last committed recipe.
        if (!await _modelGate.WaitAsync(TimeSpan.FromSeconds(10), cancellation)) return (429, J.Err("model_workshop_busy"));
        try
        {
            const int notRecorded = 0;
            var known = game.CommitModelTool(token, data, name, arguments, () => (notRecorded, new JsonObject()));
            if (known.Item1 != notRecorded) return known;

            var (status, error, id, recipe) = name == CreateModelTool ? PlanCreation(arguments) : PlanReshape(arguments);
            if (recipe is null) return (status, J.Err(error));
            if (await _sculta.BuildAsync(recipe.ToSculta(), cancellation) is not { } bytes) return (502, J.Err("model_build_failed"));
            var tris = InspectTris(bytes);
            if (tris is <= 0 or > MaxTris || bytes.Length > MaxAssetBytes) return (422, J.Err("model_rejected"));
            return game.CommitModelTool(token, data, name, arguments,
                () => Publish(token, id, recipe, bytes, tris, place: name == CreateModelTool));
        }
        finally { _modelGate.Release(); }
    }

    /// <summary>Checks a proposal from the hosted AI with the same rules used when it is built.</summary>
    public string? CheckModel(JsonObject arguments)
    {
        if (_sculta is null) return "model_workshop_unavailable";
        var (_, error, _, recipe) = arguments.ContainsKey("asset") ? PlanReshape(arguments) : PlanCreation(arguments);
        return recipe is null ? error : null;
    }

    private (int, string, string, ModelRecipe?) PlanCreation(JsonObject arguments)
    {
        if (arguments.Any(entry => entry.Key is not ("name" or "parts")) || J.Str(arguments["name"]).Trim().Length == 0)
            return (400, "invalid_tool_arguments", "", null);
        if (ModelRecipe.Read(arguments["parts"]) is not { } recipe) return (400, "invalid_model_parts", "", null);
        lock (_lock)
        {
            var assets = AssetsOf(LoadCatalog());
            if (assets.Count >= MaxAssets) return (507, "catalog_full", "", null);
            var taken = assets.OfType<JsonObject>().Select(entry => J.Str(entry["id"])).ToHashSet(StringComparer.Ordinal);
            var root = GuardianPrefix + Slug(J.Clean(arguments["name"], 40), "modelo");
            var id = root;
            for (var number = 2; taken.Contains(id); number++) id = $"{root}-{number}";
            return (200, "", id, recipe);
        }
    }

    // Either a new list of parts, or one overall dimension in metres (set, or add to the current one).
    private (int, string, string, ModelRecipe?) PlanReshape(JsonObject arguments)
    {
        if (arguments.Any(entry => entry.Key is not ("asset" or "parts" or "dimension" or "operation" or "value")))
            return (400, "invalid_tool_arguments", "", null);
        var id = J.Str(arguments["asset"]);
        ModelRecipe? current;
        lock (_lock)
            current = ModelRecipe.Read(AssetsOf(LoadCatalog()).OfType<JsonObject>()
                .FirstOrDefault(entry => J.Str(entry["id"]) == id)?["recipe"]);
        if (current is null) return (404, "model_not_editable", "", null);
        if (arguments.ContainsKey("parts"))
        {
            if (arguments.Count != 2) return (400, "invalid_tool_arguments", "", null);
            return ModelRecipe.Read(arguments["parts"]) is { } replaced
                ? (200, "", id, replaced) : (400, "invalid_model_parts", "", null);
        }

        var dimension = J.Str(arguments["dimension"]);
        var operation = J.Str(arguments["operation"]);
        if (dimension is not ("width" or "height" or "depth") || operation is not ("set" or "add") ||
            !J.TryFloat(arguments["value"], out var value)) return (400, "invalid_tool_arguments", "", null);
        var (width, height, depth) = current.Size();
        var previous = dimension switch { "width" => width, "height" => height, _ => depth };
        return current.Resize(dimension, operation == "add" ? previous + value : value) is { } resized
            ? (200, "", id, resized) : (409, "model_parameter_out_of_range", "", null);
    }

    // Runs under the world lock; the lock order is always world, then catalog.
    private (int, JsonObject) Publish(string? token, string id, ModelRecipe recipe, byte[] bytes, int tris, bool place)
    {
        var (width, height, depth) = recipe.Size();
        var sha = Convert.ToHexStringLower(SHA256.HashData(bytes));
        // The engine scales a model's largest side to scaleM.
        var entry = Entry(id, "", sha, Math.Max(width, Math.Max(height, depth)), tris, bytes.Length, null,
            game.SessionName(token) ?? "jogador");
        entry["recipe"] = recipe.ToJson();
        try { lock (_lock) Store(bytes, sha, entry); }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            log.LogError("Model storage is unavailable: {Message}", ex.Message);
            return (507, J.Err("storage_unavailable"));
        }

        var (status, result) = place ? game.PlaceModel(token, id) : game.AnnounceModel(id);
        if (status != 200)
        {
            lock (_lock) Remove(id);
            return (status, result);
        }
        result["model"] = Describe(id, recipe);
        result["reply"] = $"{(place ? "Criei" : "Refiz")} {id[GuardianPrefix.Length..]}: " +
            FormattableString.Invariant($"{height:0.##} m de altura, {width:0.##} m de largura e {depth:0.##} m de profundidade")
                .Replace('.', ',') + ".";
        return (200, result);
    }

    private void Remove(string id)
    {
        var catalog = (JsonObject)LoadCatalog().DeepClone();
        var assets = AssetsOf(catalog);
        for (var i = assets.Count - 1; i >= 0; i--)
            if (J.Str(assets[i]?["id"]) == id) assets.RemoveAt(i);
        SaveCatalog(catalog);
        _catalog = catalog;
    }

    private static JsonObject Describe(string id, ModelRecipe recipe)
    {
        var (width, height, depth) = recipe.Size();
        return new JsonObject
        {
            ["asset"] = id, ["width"] = Math.Round(width, 3), ["height"] = Math.Round(height, 3),
            ["depth"] = Math.Round(depth, 3), ["parts"] = recipe.ToJson(),
        };
    }
}
