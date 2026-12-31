using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// A server record of a scattered copy the players carried elsewhere: its resource id, its latest place and turn in
/// engine axes and, for an uprooted plant, the bare soil it left. It uses no renderer type.
/// </summary>
internal sealed record WorldRelocation(string Id, double X, double Y, double Z, double Yaw, WorldRootHollow? Hollow)
{
    /// <summary>Reads the records of a full edit list, in its order. A map without any costs one text search.</summary>
    internal static List<WorldRelocation> ReadAll(string json)
    {
        var records = new List<WorldRelocation>();
        if (!json.Contains("relocate", StringComparison.Ordinal)) return records;
        using var document = JsonDocument.Parse(json);
        if (document.RootElement.ValueKind != JsonValueKind.Array) return records;
        foreach (var edit in document.RootElement.EnumerateArray())
            if (Read(edit) is { } record) records.Add(record);
        return records;
    }

    /// <summary>Reads one edit, or null when it is not a relocation with an id and a place.</summary>
    internal static WorldRelocation? Read(JsonElement edit)
    {
        if (edit.ValueKind != JsonValueKind.Object || Text(edit, "kind") != "relocate" || Text(edit, "id") is not { } id) return null;
        double x = Number(edit, "x"), y = Number(edit, "y"), z = Number(edit, "z"), yaw = Number(edit, "rot");
        if (!double.IsFinite(x + y + z)) return null;
        return new(id, x, y, z, double.IsFinite(yaw) ? yaw : 0, ReadHollow(edit));
    }

    /// <summary>The record of a copy a player just let rest at an engine place, with the bare soil it left, if any.</summary>
    internal static WorldRelocation Of<TSet>(WorldCarryItem<TSet> item, double x, double y, double z, double yaw, WorldRootHollows hollows)
        where TSet : WorldScatterSet
    {
        WorldRootHollow? hollow = hollows.All.TryGetValue(item.Id, out var bare) ? bare : null;
        return new(item.Id, x, y, z, yaw, hollow);
    }

    /// <summary>The event that shares this place with the other players; the server sets the time of the soil.</summary>
    internal string ShareEvent(string asset)
    {
        static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
        var hollow = Hollow is { } bare
            ? $",\"hollow\":{{\"x\":{N(bare.X)},\"y\":{N(bare.Y)},\"z\":{N(bare.Z)},\"r\":{N(bare.Radius)}}}" : "";
        var (id, model) = (JavaScriptEncoder.Default.Encode(Id), JavaScriptEncoder.Default.Encode(asset));
        return $"{{\"worldOp\":{{\"action\":\"relocate\",\"id\":\"{id}\",\"asset\":\"{model}\"," +
            $"\"x\":{N(X)},\"y\":{N(Y)},\"z\":{N(Z)},\"rot\":{N(Yaw)}{hollow}}}}}";
    }

    // The record's time is in seconds.
    private static WorldRootHollow? ReadHollow(JsonElement edit)
    {
        if (!edit.TryGetProperty("hollow", out var hollow) || hollow.ValueKind != JsonValueKind.Object) return null;
        double x = Number(hollow, "x"), y = Number(hollow, "y"), z = Number(hollow, "z"), radius = Number(hollow, "r"), at = Number(hollow, "at") * 1000;
        return double.IsFinite(x + y + z + radius + at) ? new(x, y, z, radius, at) : null;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
