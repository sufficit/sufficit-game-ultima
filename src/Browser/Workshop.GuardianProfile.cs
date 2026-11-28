using System.Net.Http.Json;
using System.Text.Json;

namespace Ultima.Browser;

public sealed partial class Workshop
{
    private JsonElement? _guardianProfile;

    private async Task<JsonElement> GuardianProfileAsync(CancellationToken token)
    {
        if (_guardianProfile is { } cached) return cached;
        var profile = await http.GetFromJsonAsync<JsonElement>("ai/guardian.json", token);
        if (profile.ValueKind != JsonValueKind.Object)
            throw new JsonException("Invalid Guardian instruction profile.");
        _guardianProfile = profile;
        return profile;
    }

    private static string ProfileText(JsonElement profile, string key)
    {
        if (!profile.TryGetProperty(key, out var value))
            throw new JsonException($"Missing Guardian profile entry: {key}.");
        return value.ValueKind == JsonValueKind.Array
            ? string.Join('\n', value.EnumerateArray().Select(ReadLine))
            : ReadLine(value);

        static string ReadLine(JsonElement line) => line.ValueKind == JsonValueKind.String &&
            line.GetString()?.Trim() is { Length: > 0 }
                ? line.GetString()!
                : throw new JsonException("Guardian instructions must contain nonempty strings.");
    }
}
