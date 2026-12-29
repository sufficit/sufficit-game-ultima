using System.Security.Cryptography;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Formats.Gltf;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The models of the world by asset id: files of the signed catalog, loaded once and checked against their hash, and
/// models registered while the game runs. It needs no view.
/// </summary>
internal sealed class WorldModelLibrary
{
    private readonly Dictionary<string, Task<Scene?>> _models = new(StringComparer.Ordinal);
    private readonly Dictionary<string, double> _registered = new(StringComparer.Ordinal);
    // How far each loaded model reaches where it touches the ground, at scale 1 (ModelPrototype.FootOf).
    private readonly Dictionary<Scene, double> _feet = [];
    // The geometry of each loaded model, read once and shared by every copy.
    private readonly Dictionary<Scene, ObstacleShape> _shapes = [];
    private Task<Dictionary<string, (string File, string Sha256)>>? _catalog;

    /// <summary>Reaches the site that serves the catalog; without it only registered models exist.</summary>
    internal HttpClient? Http { get; set; }

    /// <summary>What the view changes in a catalog model before anyone uses it, such as its textures.</summary>
    internal Func<string, Scene, Task>? Dress { get; init; }

    internal IEnumerable<string> LoadedIds => _models.Keys.Where(id => Loaded(id) is not null);

    internal int Pending => _models.Values.Count(model => !model.IsCompleted);

    internal bool IsRegistered(string id) => _registered.ContainsKey(id);

    /// <summary>The size a model has in the world: its own when registered, otherwise the catalog's.</summary>
    internal double Size(string id) => _registered.TryGetValue(id, out var size) ? size : WorldAssetCanon.Size(id);

    /// <summary>The model when its file has already arrived.</summary>
    internal Scene? Loaded(string id) =>
        _models.TryGetValue(id, out var model) && model.IsCompletedSuccessfully ? model.Result : null;

    /// <summary>The model, loading its file on the first request; null when it is unknown or refused.</summary>
    internal Task<Scene?> LoadAsync(string id)
    {
        if (!_models.TryGetValue(id, out var model)) _models[id] = model = ReadAsync(id);
        return model;
    }

    /// <summary>
    /// Adds a model received while the game runs, or replaces one registered before (returned in Replaced). Ids of the
    /// catalog and files without geometry are refused.
    /// </summary>
    internal async Task<(bool Accepted, Scene? Replaced)> RegisterAsync(string id, byte[] bytes, double size)
    {
        if (string.IsNullOrEmpty(id) || !double.IsFinite(size) || size <= 0 || bytes.Length < 12 ||
            !bytes.AsSpan(0, 4).SequenceEqual("glTF"u8) || (!IsRegistered(id) && await LoadAsync(id) is not null)) return default;

        var source = GltfReader.Read(bytes);
        if (!source.Traverse().Any(node => node.Mesh?.Primitives.Any(p => p.Positions.Length > 0) == true)) return default;
        var replaced = Loaded(id);
        if (replaced is not null)
        {
            _feet.Remove(replaced);
            _shapes.Remove(replaced);
        }
        _models[id] = Task.FromResult<Scene?>(source);
        _registered[id] = size;
        return (true, replaced);
    }

    /// <summary>How far a loaded model reaches on the ground at scale 1, or 0 while its file has not arrived.</summary>
    internal double Foot(string id)
    {
        if (Loaded(id) is not { } source) return 0;
        if (!_feet.TryGetValue(source, out var foot))
            _feet[source] = foot = ModelPrototype.FootOf(ModelPrototype.Bake(source, Size(id), id));
        return foot;
    }

    /// <summary>The geometry of a loaded model at its world size, or null while its file has not arrived.</summary>
    internal ObstacleShape? Shape(string id)
    {
        if (Loaded(id) is not { } source) return null;
        if (!_shapes.TryGetValue(source, out var shape))
            _shapes[source] = shape = GraphicsObstacleShape.From(ModelPrototype.Bake(source, Size(id), id));
        return shape;
    }

    /// <summary>
    /// A loaded model ready to be scattered: one mesh at its world size, what blocks the player and its reach on the
    /// ground; null while its file has not arrived. Copies of a registered model block as planted objects do.
    /// </summary>
    internal (Mesh Mesh, ObstacleShape? Shape, double Foot)? Scattered(string id, string name)
    {
        if (Loaded(id) is not { } source) return null;
        var mesh = ModelPrototype.Bake(source, Size(id), name);
        if (!_feet.TryGetValue(source, out var foot)) _feet[source] = foot = ModelPrototype.FootOf(mesh);
        var blocks = IsRegistered(id) ? WorldObstacleRules.Label(id, true) is not null : WorldObstacleRules.IsSolid(id);
        return (mesh, blocks ? GraphicsObstacleShape.From(mesh) : null, foot);
    }

    private async Task<Scene?> ReadAsync(string id)
    {
        if (Http is not { } http) return null;
        _catalog ??= ReadCatalogAsync(http);
        try
        {
            if (!(await _catalog).TryGetValue(id, out var entry)) return null;
            var bytes = await http.GetByteArrayAsync(entry.File + "?h=" + entry.Sha256);
            // Bytes that do not match the signed catalog are refused, as in the Babylon.js game.
            if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(entry.Sha256, StringComparison.Ordinal)) return null;
            var source = GltfReader.Read(bytes);
            if (Dress is { } dress) await dress(id, source);
            GraphicsFoliageWind.Apply(id, source);
            return source;
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or JsonException) { return null; }
    }

    private static async Task<Dictionary<string, (string, string)>> ReadCatalogAsync(HttpClient http)
    {
        var catalog = new Dictionary<string, (string, string)>(StringComparer.Ordinal);
        try
        {
            using var document = JsonDocument.Parse(await http.GetStringAsync("assets/assets.json"));
            foreach (var asset in document.RootElement.GetProperty("assets").EnumerateArray())
                if (Text(asset, "id") is { } id && Text(asset, "file") is { } file && Text(asset, "sha256") is { } sha)
                    catalog[id] = (file, sha);
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException) { }
        return catalog;
    }

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
