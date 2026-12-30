using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// Reads who is in an authored scene and who talks to whom from the outside data. Entries without a valid id,
/// repeated ids and characters past the limit are left out. It uses no renderer type.
/// </summary>
internal sealed class WorldCastRoster
{
    internal const int MaxCharacters = 48;
    private const int MaxExchanges = 256, MaxId = 128, MaxName = 28, MaxTitle = 40, MaxPlaces = 256;
    private readonly Dictionary<string, int> _indices = new(StringComparer.Ordinal);

    /// <summary>The characters, in the order the data lists them.</summary>
    internal List<WorldCastCharacter> Characters { get; } = [];

    /// <summary>The conversations between two different characters of the roster.</summary>
    internal List<WorldCastExchange> Exchanges { get; } = [];

    internal bool Contains(string id) => _indices.ContainsKey(id);

    /// <summary>Where the data puts each character, in roster order.</summary>
    internal WorldCastEntry[] Places() => Characters.Select(character => character.Place).ToArray();

    /// <summary>
    /// The characters that walk to each other, two indices per conversation. Nobody does when the data already
    /// gives every character a spot.
    /// </summary>
    internal int[] Pairs() => Characters.All(character => character.Place.Spot >= 0) ? []
        : Exchanges.SelectMany(exchange => new[] { exchange.From, exchange.To }).ToArray();

    internal static WorldCastRoster Read(JsonElement snapshot)
    {
        var roster = new WorldCastRoster();
        foreach (var entry in Items(snapshot, "characters"))
        {
            if (roster.Characters.Count == MaxCharacters) break;
            if (entry.ValueKind != JsonValueKind.Object || Text(entry, "id") is not { Length: > 0 and <= MaxId } id ||
                !roster._indices.TryAdd(id, roster.Characters.Count)) continue;
            roster.Characters.Add(new(id, Line(entry, "name", MaxName),
                new(Text(entry, "station"), Text(entry, "state"), Index(entry, "spot"), Index(entry, "desk")), entry));
        }
        foreach (var exchange in Items(snapshot, "exchanges").Take(MaxExchanges))
            if (exchange.ValueKind == JsonValueKind.Object && Text(exchange, "from") is { } from && Text(exchange, "to") is { } to &&
                roster._indices.TryGetValue(from, out var a) && roster._indices.TryGetValue(to, out var b) && a != b)
                roster.Exchanges.Add(new(a, b, Line(exchange, "title", MaxTitle)));
        return roster;
    }

    /// <summary>A trimmed text of at most that many characters, never cut inside a surrogate pair.</summary>
    internal static string Line(JsonElement entry, string key, int length)
    {
        var value = Text(entry, key)?.Trim() ?? "";
        return value.Length <= length ? value : value[..(char.IsHighSurrogate(value[length - 1]) ? length - 1 : length)];
    }

    private static int Index(JsonElement entry, string key) =>
        entry.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.Number &&
        value.TryGetInt32(out var index) && index is >= 0 and < MaxPlaces ? index : -1;

    private static IEnumerable<JsonElement> Items(JsonElement entry, string key) =>
        entry.ValueKind == JsonValueKind.Object && entry.TryGetProperty(key, out var values) && values.ValueKind == JsonValueKind.Array
            ? values.EnumerateArray() : [];

    private static string? Text(JsonElement entry, string key) =>
        entry.TryGetProperty(key, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
