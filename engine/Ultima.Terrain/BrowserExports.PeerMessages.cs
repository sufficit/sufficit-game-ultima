using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

// Peer room rules for net.js on the main thread, see WorldPeerMessages.
internal static partial class BrowserExports
{
    [JSExport]
    internal static string PeerRoom(string? requested) => WorldPeerMessages.Room(requested);

    [JSExport]
    internal static string PeerName(string? value) => WorldPeerMessages.Name(value);

    [JSExport]
    internal static string RemotePeerName(string? value) => WorldPeerMessages.RemoteName(value);

    [JSExport]
    internal static string PeerChat(string? value) => WorldPeerMessages.Chat(value);

    // [retry interval ms, maximum retries] for resending a WebRTC offer.
    [JSExport]
    internal static double[] PeerOfferRetry() => [WorldPeerMessages.OfferRetryMs, WorldPeerMessages.OfferRetryMax];
}
