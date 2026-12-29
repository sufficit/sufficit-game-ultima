using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    internal const string CreateModelTool = "create_model", ReshapeModelTool = "reshape_model";
    private const string GuardianModelPrefix = "guardian.";
    private static readonly string[] PartShapes = ["box", "cylinder", "cone", "sphere", "ring", "barrel"];
    private static readonly CultureInfo Brazilian = CultureInfo.GetCultureInfo("pt-BR");

    private const string PartsSchema = """
        {"type":"array","minItems":1,"maxItems":16,"items":{"type":"object","properties":{
          "shape":{"type":"string","enum":["box","cylinder","cone","sphere","ring","barrel"]},
          "width":{"type":"number","description":"Metres"},
          "height":{"type":"number","description":"Metres"},
          "depth":{"type":"number","description":"Metres"},
          "x":{"type":"number","description":"Centre offset in metres"},
          "y":{"type":"number","description":"Height of the base of this part above ground, in metres"},
          "z":{"type":"number","description":"Centre offset in metres"},
          "color":{"type":"string","description":"#RRGGBB"},
          "material":{"type":"string","enum":["wood","metal","stone","plastic"]}},
          "required":["shape","width","height","depth","color"],"additionalProperties":false}}
        """;

    // Offered only when the server reports a configured model workshop.
    private static void AddShapeTools(JsonArray tools, JsonElement? models)
    {
        if (models is not { } editable) return;
        tools.Add(Tool(CreateModelTool, "Build a new 3D model from simple parts and place it near the player.", new JsonObject
        {
            ["name"] = new JsonObject { ["type"] = "string", ["description"] = "Short name in Portuguese" },
            ["parts"] = JsonNode.Parse(PartsSchema),
        }, "name", "parts"));
        var ids = editable.EnumerateArray().Select(model => (JsonNode?)model.GetProperty("asset").GetString()).ToArray();
        if (ids.Length == 0) return;
        tools.Add(Tool(ReshapeModelTool,
            "Change the shape of a model built with create_model. Send dimension, operation and value, or a full new parts list.",
            new JsonObject
            {
                ["asset"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray(ids) },
                ["dimension"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray("height", "width", "depth") },
                ["operation"] = new JsonObject { ["type"] = "string", ["enum"] = new JsonArray("add", "set") },
                ["value"] = new JsonObject { ["type"] = "number", ["description"] = "Metres" },
                ["parts"] = JsonNode.Parse(PartsSchema),
            }, "asset"));

        static JsonNode Tool(string name, string description, JsonObject properties, params string[] required) => new JsonObject
        {
            ["type"] = "function",
            ["function"] = new JsonObject
            {
                ["name"] = name, ["description"] = description,
                ["parameters"] = new JsonObject
                {
                    ["type"] = "object", ["properties"] = properties,
                    ["required"] = new JsonArray([.. required.Select(key => (JsonNode?)key)]), ["additionalProperties"] = false,
                },
            },
        };
    }

    // Checks the call before showing a proposal. The server validates limits, access and the model again.
    private static GardenModelProposal ReadShapeProposal(string tool, JsonElement args)
    {
        var create = tool == CreateModelTool;
        if (args.EnumerateObject().Any(p => create ? p.Name is not ("name" or "parts")
                : p.Name is not ("asset" or "parts" or "dimension" or "operation" or "value")))
            throw new JsonException("Unknown model argument.");
        var target = args.GetProperty(create ? "name" : "asset").GetString()?.Trim();
        if (string.IsNullOrEmpty(target)) throw new JsonException("The model needs a name.");
        var label = target.StartsWith(GuardianModelPrefix, StringComparison.Ordinal) ? target[GuardianModelPrefix.Length..] : Limit(target, 40);

        if (create || args.TryGetProperty("parts", out _))
        {
            var parts = args.GetProperty("parts");
            if (!create && args.EnumerateObject().Count() != 2 || parts.ValueKind != JsonValueKind.Array ||
                parts.GetArrayLength() is 0 or > 16 || !parts.EnumerateArray().All(IsPart))
                throw new JsonException("The model parts are invalid.");
            return new(args.Clone(), create
                ? $"Criar {label} com {parts.GetArrayLength()} peça(s) e colocar perto de você. Quer aplicar?"
                : $"Refazer a forma de {label} com {parts.GetArrayLength()} peça(s). Quer aplicar?");
        }

        var dimension = args.GetProperty("dimension").GetString() switch
        {
            "height" => "altura", "width" => "largura", "depth" => "profundidade",
            _ => throw new JsonException("Unknown model dimension."),
        };
        var operation = args.GetProperty("operation").GetString();
        if (operation is not ("add" or "set") || Finite(args, "value") is not { } value)
            throw new JsonException("Invalid model size.");
        return new(args.Clone(), $"{(operation == "set" ? "Definir" : "Somar")} {value.ToString("0.###", Brazilian)} m " +
            $"{(operation == "set" ? "como" : "em")} {dimension} de {label}. Quer aplicar?");
    }

    private static bool IsPart(JsonElement part) =>
        part.ValueKind == JsonValueKind.Object &&
        part.TryGetProperty("shape", out var shape) && shape.ValueKind == JsonValueKind.String && PartShapes.Contains(shape.GetString()) &&
        part.TryGetProperty("color", out var color) && color.ValueKind == JsonValueKind.String &&
        color.GetString() is { Length: 7 } hex && hex[0] == '#' && hex.Skip(1).All(char.IsAsciiHexDigit) &&
        Finite(part, "width") > 0 && Finite(part, "height") > 0 && Finite(part, "depth") > 0;

    private static double? Finite(JsonElement source, string key) =>
        source.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetDouble(out var number) && double.IsFinite(number) ? number : null;
}
