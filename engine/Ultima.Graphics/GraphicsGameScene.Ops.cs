using System.Text.Json.Nodes;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // One world operation at a time (the server's ops, as the Babylon.js game applies them): a placement is placed,
    // removed or customized in the engine's list, and a surface edit joins the engine's journal.
    private readonly WorldPlacementList _placementList = new();

    /// <summary>Applies one world op (JSON object with a kind). Unknown kinds are ignored.</summary>
    internal async Task ApplyOpAsync(string json)
    {
        if (JsonNode.Parse(json) is not JsonObject op || (string?)op["kind"] is not { } kind) return;
        switch (kind)
        {
            case "place" or "remove" or "customize":
                if (_placementList.Apply(op)) await DrawPlacementsAsync();
                return;
            case "relocate":
                RelocateOne(json);
                return;
            default:
                var brushes = _world.Ground.ApplyEdit(json);
                if (brushes.Length > 0) RefreshEdited(brushes);
                return;
        }
    }

    private Task DrawPlacementsAsync() => DrawPlacementsAsync(_placementList.ToJson());
}
