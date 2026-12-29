using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Formats.Gltf;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private readonly Dictionary<string, double> _workshopSizes = new(StringComparer.Ordinal);

    /// <summary>
    /// Registers a model received while the game runs. Registering the same workshop id again replaces its shape in
    /// every placement; ids of the site's own catalog are refused.
    /// </summary>
    internal async Task<bool> RegisterAssetAsync(string id, byte[] bytes, double size)
    {
        if (string.IsNullOrEmpty(id) || !double.IsFinite(size) || size <= 0 || bytes.Length < 12 ||
            !bytes.AsSpan(0, 4).SequenceEqual("glTF"u8) || (!_workshopSizes.ContainsKey(id) && await AssetAsync(id) is not null)) return false;

        var source = GltfReader.Read(bytes);
        if (!source.Traverse().Any(node => node.Mesh?.Primitives.Any(p => p.Positions.Length > 0) == true)) return false;
        if (_assets.TryGetValue(id, out var previous) && await previous is { } old)
        {
            var meshes = old.Traverse().Select(node => node.Mesh).OfType<Mesh>().ToHashSet();
            foreach (var key in _tinted.Keys.Where(key => meshes.Contains(key.Mesh)).ToArray()) _tinted.Remove(key);
        }
        _assets[id] = Task.FromResult<Scene?>(source);
        _workshopSizes[id] = size;
        // A map may have arrived before the workshop catalog.
        if (_placementList.Values.Any(p => (string?)p["asset"] == id)) await DrawPlacementsAsync();
        return true;
    }

    private bool AssetLoaded(string id) =>
        _assets.TryGetValue(id, out var asset) && asset.IsCompletedSuccessfully && asset.Result is not null;

    // The shape of the Babylon.js game: models registered at run time carry a suffix in "loaded", and the keys of
    // "instances" are the models the workshop offers for building, with how many shared placements use each.
    private string AssetStatus()
    {
        static string Quote(string value) => '"' + JsonEncodedText.Encode(value).ToString() + '"';
        var ids = _assets.Keys.Where(AssetLoaded).ToArray();
        var loaded = ids.Select(id => Quote(_workshopSizes.ContainsKey(id) ? id + " (runtime)" : id));
        var instances = ids.Where(id => id != "flora.lawn-strip")
            .Select(id => $"{Quote(id)}:{_placementList.Values.Count(p => (string?)p["asset"] == id)}");
        return $"{{\"loaded\":[{string.Join(',', loaded)}],\"errors\":[],\"queued\":{_assets.Values.Count(asset => !asset.IsCompleted)}," +
            $"\"loaders\":\"done\",\"instances\":{{{string.Join(',', instances)}}}}}";
    }

    private bool ScatterWorkshopAsset(JsonElement args)
    {
        if (args.GetArrayLength() < 1 || args[0].GetString() is not { } id ||
            !_workshopSizes.TryGetValue(id, out var size)) return false;
        var options = args.GetArrayLength() > 1 ? args[1] : default;
        double Option(string name) => options.ValueKind == JsonValueKind.Object ? Number(options, name) : double.NaN;
        var source = _assets[id].Result!;
        var mesh = ModelPrototype.Bake(source, size, id);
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
