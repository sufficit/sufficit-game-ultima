using System.Text.Json;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class GuardianGenius
{
    private static readonly TimeSpan StorageAcknowledgmentTimeout = TimeSpan.FromSeconds(5);

    private static async Task<ConversationTurnResult> ConfirmSavedReplyAsync(IJSObjectReference module, string id,
        ConversationTurnResult unconfirmed, CancellationToken token)
    {
        if (token.IsCancellationRequested) return unconfirmed;
        using var lookupTimeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        lookupTimeout.CancelAfter(StorageAcknowledgmentTimeout);
        try
        {
            var reader = new ConversationRuntime(new IndexedConversationStorage(module, readOnly: true));
            var observed = await reader.LookupTurnAsync(id, unconfirmed.TurnId, lookupTimeout.Token);
            return observed is { Status: ConversationTurnLookupStatus.Completed, Reply: { } reply }
                ? new(unconfirmed.TurnId, ConversationTurnStatus.Completed, reply) { WasReplayed = true }
                : unconfirmed;
        }
        catch (Exception error) when (error is JSException or JsonException or OperationCanceledException or ObjectDisposedException)
        {
            return unconfirmed;
        }
    }
}
