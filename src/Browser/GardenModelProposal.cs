using System.Text.Json;

namespace Ultima.Browser;

internal sealed record GardenModelProposal(JsonElement Arguments, string Preview, bool IsPlan = false)
{
    // Derived from the arguments, so a proposal restored after a reload reaches the same tool.
    internal bool IsShape => !IsPlan && (Arguments.TryGetProperty("parts", out _) || Arguments.TryGetProperty("dimension", out _));
    internal string ToolName => !IsShape ? "customize_model"
        : Arguments.TryGetProperty("asset", out _) ? Workshop.ReshapeModelTool : Workshop.CreateModelTool;
    internal string? RecoveryScope { get; init; }
    internal string? CallId { get; init; }
    internal Guid? OperationId { get; init; }
    internal Workshop.GardenProperty? Property { get; init; }
}
