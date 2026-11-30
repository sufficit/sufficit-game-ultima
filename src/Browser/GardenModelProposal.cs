using System.Text.Json;

namespace Ultima.Browser;

internal sealed record GardenModelProposal(JsonElement Arguments, string Preview, bool IsPlan = false)
{
    internal string? CallId { get; init; }
    internal Guid? OperationId { get; init; }
    internal Workshop.GardenProperty? Property { get; init; }
}
