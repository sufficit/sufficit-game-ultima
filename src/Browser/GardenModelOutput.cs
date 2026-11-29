using System.Text.Json;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

/// <summary>Adapts the browser model's tool envelope once at the game boundary.</summary>
internal sealed record GardenModelOutput(ModelTextDelta? Text, IReadOnlyList<ModelToolCall> Calls)
{
    internal static GardenModelOutput Read(string output)
    {
        using var document = JsonDocument.Parse(output);
        var root = document.RootElement;
        var calls = new List<ModelToolCall>();
        foreach (var item in root.GetProperty("calls").EnumerateArray())
        {
            if (item.GetProperty("type").GetString() != "function")
                throw new JsonException("Expected a model function call.");
            var function = item.GetProperty("function");
            var name = function.GetProperty("name").GetString();
            var arguments = function.GetProperty("arguments").GetString();
            if (name is null || arguments is null)
                throw new JsonException("Missing model function name or arguments.");
            var id = item.TryGetProperty("id", out var callId) && callId.ValueKind == JsonValueKind.String
                ? callId.GetString() : null;
            calls.Add(new ModelToolCall(name, arguments, id));
        }

        var text = root.TryGetProperty("content", out var content) && content.ValueKind == JsonValueKind.String
            ? new ModelTextDelta(content.GetString()!) : null;
        return new(text, calls);
    }

    internal static JsonElement ReadObjectArguments(ModelToolCall call) => call.ReadArguments(out var value) switch
    {
        ModelToolArgumentsStatus.Object => value,
        ModelToolArgumentsStatus.NotObject => throw new JsonException("Expected a JSON object for garden tool arguments."),
        _ => throw new JsonException("Malformed JSON in garden tool arguments."),
    };
}
