using System.Globalization;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>A finished cell of the server's map and what was built on it. It uses no renderer type.</summary>
internal sealed record WorldMapTile(long X, long Z, string Type)
{
    /// <summary>How far above the ground the cell's mark lies, in metres, so that the ground never covers it.</summary>
    internal const double Lift = .05;

    /// <summary>Reads the whole list, {"cx,cz": {type}}, in its order. Cells without a valid place or type are left out.</summary>
    internal static List<WorldMapTile> ReadAll(string json)
    {
        var tiles = new List<WorldMapTile>();
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Object) return tiles;
        foreach (var tile in document.RootElement.EnumerateObject())
        {
            var cell = tile.Name.Split(',');
            if (cell.Length != 2 || !Coordinate(cell[0], out var x) || !Coordinate(cell[1], out var z)) continue;
            if (tile.Value.ValueKind != JsonValueKind.Object || !tile.Value.TryGetProperty("type", out var type) ||
                type.ValueKind != JsonValueKind.String) continue;
            tiles.Add(new(x, z, type.GetString()!));
        }
        return tiles;
    }

    private static bool Coordinate(string text, out long value) =>
        long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value);
}
