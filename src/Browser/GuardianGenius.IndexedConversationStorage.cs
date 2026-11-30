using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.JSInterop;
using Sufficit.AI.Harness;

namespace Ultima.Browser;

public sealed partial class GuardianGenius
{
    private sealed class IndexedConversationStorage(IJSObjectReference module,
        Func<GardenTurnRecovery?>? recovery = null) : IConversationStorage
    {
        public async ValueTask<ConversationSnapshot?> LoadAsync(string id, CancellationToken cancellationToken)
        {
            var json = await module.InvokeAsync<string?>("load", cancellationToken, id);
            return json is null ? null : JsonSerializer.Deserialize(json, GuardianGeniusJson.Default.ConversationSnapshot);
        }

        public ValueTask<bool> TrySaveAsync(string id, ConversationSnapshot next, CancellationToken cancellationToken)
        {
            var entry = recovery?.Invoke();
            var metadata = entry is null ? null : JsonSerializer.Serialize(entry, GuardianGeniusJson.Default.GardenTurnRecovery);
            return module.InvokeAsync<bool>("save", cancellationToken, id, next.Revision,
                JsonSerializer.Serialize(next, GuardianGeniusJson.Default.ConversationSnapshot), metadata);
        }
    }
}
