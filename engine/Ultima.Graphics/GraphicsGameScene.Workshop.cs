using System.Text.Json;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    /// <summary>
    /// Registers a model received while the game runs. Registering the same workshop id again replaces its shape in
    /// every placement; ids of the site's own catalog are refused.
    /// </summary>
    internal async Task<bool> RegisterAssetAsync(string id, byte[] bytes, double size)
    {
        var (accepted, replaced) = await _library.RegisterAsync(id, bytes, size);
        if (!accepted) return false;
        if (replaced is not null)
        {
            var meshes = replaced.Traverse().Select(node => node.Mesh).OfType<Mesh>().ToHashSet();
            foreach (var key in _tinted.Keys.Where(key => meshes.Contains(key.Mesh)).ToArray()) _tinted.Remove(key);
        }
        // A map may have arrived before the workshop catalog.
        if (_placementList.Values.Any(p => (string?)p["asset"] == id)) await DrawPlacementsAsync();
        return true;
    }

    // The shape of the Babylon.js game: models registered at run time carry a suffix in "loaded", and the keys of
    // "instances" are the models the workshop offers for building, with how many shared placements use each.
    private string AssetStatus()
    {
        static string Quote(string value) => '"' + JsonEncodedText.Encode(value).ToString() + '"';
        var ids = _library.LoadedIds.ToArray();
        var loaded = ids.Select(id => Quote(_library.IsRegistered(id) ? id + " (runtime)" : id));
        var instances = ids.Where(id => id != "flora.lawn-strip")
            .Select(id => $"{Quote(id)}:{_placementList.Values.Count(p => (string?)p["asset"] == id)}");
        return $"{{\"loaded\":[{string.Join(',', loaded)}],\"errors\":[],\"queued\":{_library.Pending}," +
            $"\"loaders\":\"done\",\"instances\":{{{string.Join(',', instances)}}}}}";
    }

    private bool ScatterWorkshopAsset(JsonElement args)
    {
        if (args.GetArrayLength() < 1 || args[0].GetString() is not { } id ||
            WorldWorkshopScatter.Plant(_library, id, args.GetArrayLength() > 1 ? args[1] : default, _world.Ground.Surface)
                is not { } model) return false;
        Scene.Add(new Node("scatter-" + id)
        {
            Mesh = model.Mesh,
            Instances = Scatter(model.Copies, id, model.IdPrefix, id, model.Shape, 0, foot: model.Foot),
        });
        return true;
    }
}
