using System.Text.RegularExpressions;

namespace Ultima.Terrain;

// Limits of the peer-to-peer room: room and player names, chat length and how long an offer is resent.
internal static partial class WorldPeerMessages
{
    internal const string DefaultRoom = "jardim";
    internal const string DefaultRemoteName = "Jogador";
    internal const int RoomLength = 24;
    internal const int NameLength = 40;
    internal const int ChatLength = 300;
    internal const double OfferRetryMs = 2500;
    // About one minute of resent offers while the HTTP signalling may lose messages.
    internal const int OfferRetryMax = 24;

    // Room from the query: letters, digits, '_' and '-', up to 24 characters, the garden when empty.
    internal static string Room(string? requested)
    {
        var room = RoomCharacters().Replace(string.IsNullOrEmpty(requested) ? DefaultRoom : requested, "");
        if (room.Length > RoomLength) room = room[..RoomLength];
        return room.Length == 0 ? DefaultRoom : room;
    }

    // Plain text without control characters or angle brackets, single spaced, up to 40 characters.
    internal static string Name(string? value)
    {
        var name = Whitespace().Replace(Unsafe().Replace(value ?? "", ""), " ").Trim();
        return name.Length > NameLength ? name[..NameLength] : name;
    }

    // A remote peer without a usable name shows the default.
    internal static string RemoteName(string? value) => Name(value) is { Length: > 0 } name ? name : DefaultRemoteName;

    internal static string Chat(string? value) =>
        value is { Length: > ChatLength } ? value[..ChatLength] : value ?? "";

    [GeneratedRegex("[^a-zA-Z0-9_-]")]
    private static partial Regex RoomCharacters();

    [GeneratedRegex("[\\u0000-\\u001f\\u007f<>]")]
    private static partial Regex Unsafe();

    [GeneratedRegex("\\s+")]
    private static partial Regex Whitespace();
}
