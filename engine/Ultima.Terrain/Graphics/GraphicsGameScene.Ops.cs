using System.Text.Json;
using System.Text.Json.Nodes;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // One world operation at a time (the server's ops, as the Babylon.js game applies them): a placement is placed,
    // removed or customized in the list the scene keeps, and a surface edit joins the engine's journal.
    private readonly Dictionary<string, JsonNode> _placementList = new(StringComparer.Ordinal);

    /// <summary>Applies one world op (JSON object with a kind). Unknown kinds are ignored.</summary>
    internal async Task ApplyOpAsync(string json)
    {
        if (JsonNode.Parse(json) is not JsonObject op || (string?)op["kind"] is not { } kind) return;
        switch (kind)
        {
            case "place" when (string?)op["uid"] is { } uid:
                _placementList[uid] = op;
                break;
            case "remove" when (string?)op["uid"] is { } uid:
                _placementList.Remove(uid);
                break;
            case "customize" when (string?)op["uid"] is { } uid && _placementList.TryGetValue(uid, out var placed):
                // The customized parameters replace the placement's own, key by key.
                if (placed["parameters"] is not JsonObject parameters) placed["parameters"] = parameters = [];
                foreach (var (key, value) in op["parameters"] as JsonObject ?? []) parameters[key] = value?.DeepClone();
                break;
            case "place" or "remove" or "customize":
                return;
            case "relocate":
                RelocateOne(json);
                return;
            default:
                var brushes = BrowserExports.ApplyWorldEdit(json);
                if (brushes.Length > 0) RefreshEdited(brushes);
                return;
        }
        await DrawPlacementsAsync();
    }

    // Remembers the full list a map hands over, so later ops change it.
    private void RememberPlacements(string json)
    {
        _placementList.Clear();
        if (JsonNode.Parse(json) is not JsonArray list) return;
        foreach (var item in list)
            if (item is JsonObject placement && (string?)placement["uid"] is { } uid) _placementList[uid] = placement.DeepClone();
    }

    private Task DrawPlacementsAsync() =>
        DrawPlacementsAsync("[" + string.Join(',', _placementList.Values.Select(placement => placement.ToJsonString())) + "]");
}
