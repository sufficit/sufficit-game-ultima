using System.Text.Json;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private const string SetModelColorTool = "set_model_color";
    private const string SrgbUnit = "sRGB24";

    private static string ModelColorTool(string[] properties) => JsonSerializer.Serialize(new
    {
        type = "function",
        function = new
        {
            name = SetModelColorTool,
            description = "Propose changing the color of emitted light or a model material. Use the matching color property.",
            parameters = new
            {
                type = "object",
                properties = new
                {
                    property = new { type = "string", @enum = properties },
                    value = new { type = "string", pattern = "^#[0-9A-Fa-f]{6}$", description = "The requested color as #RRGGBB" },
                    uid = new { type = "string", description = "Observed instance UID, only for one specific object" }
                },
                required = new[] { "property", "value" },
                additionalProperties = false
            }
        }
    });

    private static GardenModelProposal ReadColorProposal(JsonElement arguments, IReadOnlyDictionary<string, GardenProperty> properties)
    {
        if (arguments.ValueKind != JsonValueKind.Object ||
            arguments.EnumerateObject().Any(value => value.Name is not ("property" or "value" or "uid")) ||
            arguments.GetProperty("property").GetString() is not { } id ||
            !properties.TryGetValue(id, out var property) || property.Unit != SrgbUnit)
            throw new JsonException("Expected a color property from the garden catalog.");

        var value = arguments.GetProperty("value");
        if (value.ValueKind != JsonValueKind.String)
            throw new JsonException("Expected a hexadecimal color.");

        var uid = arguments.TryGetProperty("uid", out var target) ? target.GetString() : null;
        if (arguments.TryGetProperty("uid", out _) && string.IsNullOrWhiteSpace(uid))
            throw new JsonException("An instance UID must not be empty.");
        return CreateModelProposal(property, "set", value, uid);
    }
}
