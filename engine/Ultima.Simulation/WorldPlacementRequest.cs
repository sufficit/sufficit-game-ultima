using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// An object the server's map asks for: its uid, its asset and the placement as sent. It uses no renderer type; a view
/// loads the assets and draws the objects in the order given here.
/// </summary>
internal sealed record WorldPlacementRequest(string Uid, string Asset, JsonElement Placement)
{
    /// <summary>Whether the object has a height of its own; without one it stands on the ground.</summary>
    internal bool OwnHeight => Number(Placement, "y") is var y && !double.IsNaN(y) && y != 0;

    /// <summary>
    /// Reads the server's JSON array, nearest to the player first, so what is around the player can block as soon as its
    /// own model arrives. Entries without uid or asset are left out; those without a position come last.
    /// </summary>
    internal static List<WorldPlacementRequest> Read(string json, double playerX, double playerZ)
    {
        var requests = new List<WorldPlacementRequest>();
        using (var document = JsonDocument.Parse(json))
            foreach (var placement in document.RootElement.EnumerateArray())
                if (Text(placement, "uid") is { } uid && Text(placement, "asset") is { } asset)
                    requests.Add(new(uid, asset, placement.Clone()));
        return [.. requests.OrderBy(request => Distance(request.Placement, playerX, playerZ))];
    }

    private static double Distance(JsonElement placement, double playerX, double playerZ)
    {
        var distance = double.Hypot(Number(placement, "x") - playerX, Number(placement, "z") - playerZ);
        return double.IsNaN(distance) ? double.MaxValue : distance;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
