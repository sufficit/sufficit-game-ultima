using System.Text.Json;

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

    private static string? ReadClarification(string output)
    {
        using var document = JsonDocument.Parse(output);
        var calls = document.RootElement.GetProperty("calls");
        if (calls.GetArrayLength() != 1 || calls[0].GetProperty("type").GetString() != "function") return null;
        var function = calls[0].GetProperty("function");
        if (function.GetProperty("name").GetString() != ClarificationTool) return null;

        using var arguments = JsonDocument.Parse(function.GetProperty("arguments").GetString() ?? "");
        if (arguments.RootElement.ValueKind != JsonValueKind.Object ||
            !arguments.RootElement.TryGetProperty("question", out var question) ||
            question.ValueKind != JsonValueKind.String ||
            question.GetString()?.Trim() is not { Length: > 0 } text)
            throw new JsonException("Expected a question.");
        return Limit(text, 300);
    }
}
