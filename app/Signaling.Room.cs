using System.Text.Json.Nodes;

namespace Ultima.Server;

sealed partial class Signaling
{
    sealed class Room
    {
        public readonly Dictionary<string, Peer> Peers = new(StringComparer.Ordinal);
        public readonly Dictionary<string, List<JsonObject>> Queues = new(StringComparer.Ordinal);
    }
}
