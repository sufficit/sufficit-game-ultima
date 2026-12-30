using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>What the live session tells about another player: "add", "remove" or "pose".</summary>
internal sealed record WorldRemoteUpdate(string Op, string Id, string? Name, double X, double Z, double Yaw)
{
    /// <summary>
    /// Reads the JSON array of {op, id, name, x, z, yaw} in the order received. Entries without id or with an unknown
    /// op are left out; a number that is missing is NaN.
    /// </summary>
    internal static List<WorldRemoteUpdate> Read(string json)
    {
        var updates = new List<WorldRemoteUpdate>();
        using var document = JsonDocument.Parse(json);
        foreach (var entry in document.RootElement.EnumerateArray())
            if (Text(entry, "id") is { } id && Text(entry, "op") is { } op && op is ("add" or "remove" or "pose"))
                updates.Add(new(op, id, Text(entry, "name"), Number(entry, "x"), Number(entry, "z"), Number(entry, "yaw")));
        return updates;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
