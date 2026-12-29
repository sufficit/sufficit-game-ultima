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
            !_library.IsRegistered(id) || _library.Loaded(id) is not { } source) return false;
        var options = args.GetArrayLength() > 1 ? args[1] : default;
        double Option(string name) => options.ValueKind == JsonValueKind.Object ? Number(options, name) : double.NaN;
        var mesh = ModelPrototype.Bake(source, _library.Size(id), id);
        Scene.Add(new Node("scatter-" + id)
        {
            Mesh = mesh,
            Instances = Scatter("workshop", id, [Option("count"), Option("minScale"), Option("maxScale"),
                double.NaN, double.NaN, Option("sink"), double.NaN], id, $"catalog:glb-{id}:", id,
                WorldObstacleRules.Label(id, true) is null ? null : GraphicsObstacleShape.From(mesh),
                // A negative sink raises the copies on purpose: those keep their height.
                foot: Option("sink") < 0 ? 0 : ModelPrototype.FootOf(mesh)),
        });
        return true;
    }
}
