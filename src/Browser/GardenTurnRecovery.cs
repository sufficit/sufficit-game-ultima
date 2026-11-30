using System.Text.Json;

namespace Ultima.Browser;

internal sealed record GardenTurnRecovery(Guid TurnId, string Scope, string Engine, JsonElement Arguments,
    string Preview, bool IsPlan, string? CallId, Workshop.GardenProperty? Property, string State = "pending")
{
    internal GardenModelProposal Proposal => new(Arguments, Preview, IsPlan)
    {
        CallId = CallId, OperationId = TurnId, Property = Property, RecoveryScope = Scope,
    };
}
