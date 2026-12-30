using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// The resources the world already gave: collected objects are remembered, collected soil leaves a pit in the ground
/// and collected water stops painting it. It uses no renderer type.
/// </summary>
internal static class WorldCollected
{
    /// <summary>The radius of the pit that collected soil leaves, in metres.</summary>
    internal const double SoilRadius = 1;

    /// <summary>
    /// Applies the page's JSON array of {id, kind, x, z} to the ground and to the collected ids. Returns the ground to
    /// paint again as x, z, radius and 1 when its shape changed (0 when only its color did), or null when the JSON is
    /// not an array. An id that was already collected changes nothing.
    /// </summary>
    internal static double[]? Apply(string json, WorldGround ground, HashSet<string> collected)
    {
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array) return null;
        var brushes = new List<double>();
        var water = ground.Edits.Water(collected).ToLookup(op => op.ResourceId("water"), StringComparer.Ordinal);
        foreach (var entry in document.RootElement.EnumerateArray())
        {
            if (Text(entry, "id") is { } id)
            {
                if (!collected.Add(id)) continue;
                foreach (var op in water[id]) brushes.AddRange([op.X, op.Z, op.R, 0]);
            }
            if (Text(entry, "kind") != "soil") continue;
            double x = Number(entry, "x"), z = Number(entry, "z");
            if (!double.IsFinite(x + z)) continue;
            ground.Surface.AddDig(x, z);
            brushes.AddRange([x, z, SoilRadius, 1]);
        }
        return [.. brushes];
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
