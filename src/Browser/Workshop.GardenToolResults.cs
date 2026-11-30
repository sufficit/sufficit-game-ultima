using System.Text.Json;
using System.Text.Json.Nodes;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private static string CallId(ModelToolCall call, Guid turnId) =>
        string.IsNullOrWhiteSpace(call.CallId) ? turnId.ToString("N") : call.CallId;

    private static async Task<ModelToolResult> ObserveGardenAsync(string callId, JsonElement arguments,
        Func<JsonElement, CancellationToken, Task<JsonObject>> inspect, CancellationToken token)
    {
        try
        {
            var scene = await inspect(arguments, token);
            return new ModelToolResult(callId, ModelToolOutcome.Succeeded, JsonSerializer.SerializeToElement(scene));
        }
        catch (WorkshopException ex) when (!token.IsCancellationRequested)
        {
            var outcome = (int?)ex.StatusCode is >= 400 and < 500 ? ModelToolOutcome.Rejected : ModelToolOutcome.Unknown;
            return new ModelToolResult(callId, outcome,
                JsonSerializer.SerializeToElement(new { error = ex.Code ?? "scene_unavailable" }));
        }
    }

    private static string ToolResultJson(ModelToolResult result) => JsonSerializer.Serialize(new
    {
        tool_call_id = result.CallId,
        outcome = result.Outcome.ToString().ToLowerInvariant(),
        result = result.Payload,
    });

    private static ModelToolResult GardenEditReceipt(string callId, JsonElement payload)
    {
        var outcome = payload.ValueKind == JsonValueKind.Object && payload.TryGetProperty("applied", out var applied) &&
            applied.ValueKind == JsonValueKind.Number && applied.TryGetInt32(out var count) && count > 0
            ? ModelToolOutcome.Succeeded : ModelToolOutcome.Unknown;
        return new ModelToolResult(callId, outcome, payload.ValueKind == JsonValueKind.Undefined
            ? JsonSerializer.SerializeToElement<object?>(null) : payload);
    }

    private static string? GardenReceiptReply(ModelToolResult receipt, GardenProperty property)
    {
        if (receipt.Outcome == ModelToolOutcome.Rejected)
            return "A alteração ultrapassaria os limites do modelo. Nenhuma instância foi alterada.";
        if (receipt.Outcome != ModelToolOutcome.Succeeded ||
            !receipt.Payload.TryGetProperty("operations", out var operations) || operations.ValueKind != JsonValueKind.Array)
            return null;

        var values = operations.EnumerateArray()
            .Where(operation => operation.TryGetProperty("parameters", out var parameters) &&
                parameters.TryGetProperty(property.Key, out _))
            .Select(operation => DisplayValue(operation.GetProperty("parameters").GetProperty(property.Key), property.Unit, "set"))
            .Distinct(StringComparer.Ordinal).ToArray();
        return values.Length == 0 ? null : $"{property.Label}: {string.Join(", ", values)}.";
    }
}
