using System.Text.Json;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private const string ClarificationTool = "ask_clarification";
    private const string ClarificationSchema = """
        {"type":"function","function":{"name":"ask_clarification",
        "description":"Ask the player for information that is needed before proposing a change.",
        "parameters":{"type":"object","properties":{"question":{"type":"string"}},
        "required":["question"],"additionalProperties":false}}}
        """;

    private static string? ReadClarification(IReadOnlyList<ModelToolCall> calls)
    {
        if (calls is not [{ Name: ClarificationTool } call]) return null;
        using var arguments = JsonDocument.Parse(call.Arguments);
        if (arguments.RootElement.ValueKind != JsonValueKind.Object ||
            !arguments.RootElement.TryGetProperty("question", out var question) ||
            question.ValueKind != JsonValueKind.String ||
            question.GetString()?.Trim() is not { Length: > 0 } text)
            throw new JsonException("Expected a question.");
        return Limit(text, 300);
    }
}
