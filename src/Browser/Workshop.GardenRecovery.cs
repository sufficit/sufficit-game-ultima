using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private static string GardenRecoveryScope(Endpoint endpoint) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(endpoint.Api + "\n" + endpoint.Token)));

    internal async Task<(GuardianTurnResult Result, string Engine)?> ReadLatestGardenRecoveryAsync(CancellationToken token)
    {
        try
        {
            var endpoint = await EndpointAsync(token);
            if (string.IsNullOrEmpty(endpoint.Token)) return null;
            var entry = await _genius.ReadGardenRecoveryAsync(GardenRecoveryScope(endpoint), null, token);
            if (entry is null || entry.State is not ("pending" or "confirmed")) return null;
            return (await RestoreGardenTurnAsync(endpoint, entry, token), entry.Engine);
        }
        catch (Exception ex) when (!token.IsCancellationRequested &&
            ex is JSException or HttpRequestException or JsonException or OperationCanceledException)
        {
            return null;
        }
    }

    internal Task DismissGardenProposalAsync(GardenModelProposal proposal, CancellationToken token) =>
        TryUpdateGardenRecoveryAsync(proposal, "pending", "dismissed", token);

    private async Task TryUpdateGardenRecoveryAsync(GardenModelProposal proposal, string from, string to,
        CancellationToken token)
    {
        if (proposal.RecoveryScope is not { } scope || proposal.OperationId is not { } turnId) return;
        try { await _genius.ChangeGardenRecoveryAsync(scope, turnId, from, to, token); }
        catch (JSException) when (!token.IsCancellationRequested) { }
    }

    private async Task<GuardianTurnResult> RestoreGardenTurnAsync(Endpoint endpoint, GardenTurnRecovery entry,
        CancellationToken token)
    {
        var source = GeniusSource(entry.Engine);
        if (entry.State == "pending")
            return new(entry.Preview, source, KeepDraft: true, Proposal: entry.Proposal,
                HistoryStatus: ConversationTurnStatus.Completed);
        if (entry.State is not ("confirmed" or "received"))
            return new("Essa proposta não está mais pendente.", source, HistoryStatus: ConversationTurnStatus.Completed);

        try
        {
            var result = await GetAsync<JsonElement>(endpoint, GardenRoute + "/receipt?operationId=" + entry.TurnId.ToString("D"), 8, token);
            var outcome = await ReadGardenReceiptAsync(entry.Proposal, result, source, token);
            if (!outcome.KeepDraft)
                await TryUpdateGardenRecoveryAsync(entry.Proposal, "confirmed", "received", token);
            return outcome with { HistoryStatus = ConversationTurnStatus.Completed };
        }
        catch (Exception ex) when (!token.IsCancellationRequested &&
            ex is HttpRequestException or JSException or JsonException or OperationCanceledException)
        {
            return GuardianTurnResult.Retry("Ainda não consegui recuperar o recibo. Confira o cenário antes de tentar novamente.", source)
                with { HistoryStatus = ConversationTurnStatus.Completed };
        }
    }

    private Task<GuardianTurnResult> ReadGardenReceiptAsync(GardenModelProposal proposal, JsonElement result,
        string source, CancellationToken token)
    {
        var reply = proposal.CallId is { } callId && proposal.Property is { } property
            ? GardenReceiptReply(GardenEditReceipt(callId, result), property) : ReadReply(result);
        return GardenReplyAsync(result, reply, source, token);
    }
}
