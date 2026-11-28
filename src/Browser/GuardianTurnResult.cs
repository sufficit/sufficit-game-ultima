using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

/// <summary>The visible reply and whether the submitted text should stay available to retry.</summary>
internal sealed record GuardianTurnResult(string Reply, string Source, bool KeepDraft = false, GardenModelProposal? Proposal = null,
    string? QualityOutcome = null, ConversationTurnStatus? HistoryStatus = null)
{
    internal PendingGardenQuantity? PendingQuantity { get; init; }

    public bool ShouldRecordReply => HistoryStatus is null or ConversationTurnStatus.RecoverableFailure;

    public static GuardianTurnResult Retry(string reply, string source = "") => new(reply, source, KeepDraft: true);
}
