using System.Text.Json.Nodes;

namespace Ultima.Terrain;

/// <summary>
/// The map's placements as the server describes them, by uid. World operations change it one at a time, and the map is
/// placed again from it. It uses no renderer type.
/// </summary>
internal sealed class WorldPlacementList
{
    private readonly Dictionary<string, JsonNode> _placements = new(StringComparer.Ordinal);

    /// <summary>Remembers the full list a map hands over (server JSON array), so later operations change it.</summary>
    internal void Read(string json)
    {
        _placements.Clear();
        if (JsonNode.Parse(json) is not JsonArray list) return;
        foreach (var item in list)
            if (item is JsonObject placement && (string?)placement["uid"] is { } uid) _placements[uid] = placement.DeepClone();
    }

    /// <summary>
    /// Applies a "place", "remove" or "customize" operation. Returns whether the map must be placed again: not without
    /// a uid, nor when the customized placement is unknown.
    /// </summary>
    internal bool Apply(JsonObject op)
    {
        if ((string?)op["uid"] is not { } uid) return false;
        switch ((string?)op["kind"])
        {
            case "place":
                _placements[uid] = op;
                return true;
            case "remove":
                _placements.Remove(uid);
                return true;
            case "customize" when _placements.TryGetValue(uid, out var placed):
                // The customized parameters replace the placement's own, key by key.
                if (placed["parameters"] is not JsonObject parameters) placed["parameters"] = parameters = [];
                foreach (var (key, value) in op["parameters"] as JsonObject ?? []) parameters[key] = value?.DeepClone();
                return true;
            default:
                return false;
        }
    }

    /// <summary>
    /// How many placements use a model. A map may arrive before the workshop catalog: when a model in use arrives, the
    /// map is placed again.
    /// </summary>
    internal int Count(string asset) => _placements.Values.Count(placement => (string?)placement["asset"] == asset);

    /// <summary>The list as the server's JSON array.</summary>
    internal string ToJson() => "[" + string.Join(',', _placements.Values.Select(placement => placement.ToJsonString())) + "]";
}
