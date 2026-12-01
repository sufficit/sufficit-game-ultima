using System.Text.Json;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class GuardianGenius
{
    private sealed class IndexedConversationStorage(IJSObjectReference module,
        Func<GardenTurnRecovery?>? recovery = null, bool readOnly = false) : IConversationStorage
    {
        public async ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken)
        {
            var json = await module.InvokeAsync<string?>(readOnly ? "loadSaved" : "load", cancellationToken, id);
            return json is null ? null : JsonSerializer.Deserialize(json, GuardianGeniusJson.Default.ConversationSnapshot);
        }

        public async ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken)
        {
            var entry = recovery?.Invoke();
            var metadata = entry is null ? null : JsonSerializer.Serialize(entry, GuardianGeniusJson.Default.GardenTurnRecovery);
            var snapshot = JsonSerializer.Serialize(next, GuardianGeniusJson.Default.ConversationSnapshot);
            if (readOnly) throw new NotSupportedException("The recovery adapter only reads saved turns.");
            cancellationToken.ThrowIfCancellationRequested();

            // Cancelling the interop wait does not abort an IndexedDB transaction.
            using var acknowledgment = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            acknowledgment.CancelAfter(StorageAcknowledgmentTimeout);
            try
            {
                return await module.InvokeAsync<bool>("save", acknowledgment.Token, id, next.Revision, snapshot, metadata);
            }
            catch (Exception error) when (error is OperationCanceledException or JSDisconnectedException)
            {
                throw new ConversationCommitUnconfirmedException(error);
            }
        }
    }
}
