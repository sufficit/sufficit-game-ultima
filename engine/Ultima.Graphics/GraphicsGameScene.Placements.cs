using System.Net.Http.Json;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sufficit.Graphics;
using Sufficit.Graphics.Formats.Gltf;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Shared placements use signed catalog assets, registered workshop models and garden lanterns.
    private readonly Dictionary<string, Node> _placements = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Task<Scene?>> _assets = new(StringComparer.Ordinal);
    private Task<Dictionary<string, (string File, string Sha256)>>? _catalog;
    private HttpClient? _http;
    private int _placementRevision;

    /// <summary>Base address of the site, for the asset catalog and files.</summary>
    internal string? AssetBase { get; set; }

    /// <summary>Placements drawn, for the measurement probe.</summary>
    internal int PlacementCount => _placements.Count;

    // The asset of each placement, for collecting it (resource id "placed:" plus the uid).
    private readonly Dictionary<string, string> _placementAssets = new(StringComparer.Ordinal);

    // A collected placement stays in the map until the server removes it; meanwhile it is not drawn.
    private void HideCollectedPlacements()
    {
        foreach (var (uid, node) in _placements) node.Visible = !_collected.Contains("placed:" + uid);
        _obstaclesDirty = true;
    }

    /// <summary>
    /// Replaces the placed objects with the map's placements (server JSON array). Assets load once and every placement
    /// clones the asset's nodes, sharing meshes and materials.
    /// </summary>
    internal Task SetPlacementsAsync(string json)
    {
        RememberPlacements(json);
        return DrawPlacementsAsync(json);
    }

    private async Task DrawPlacementsAsync(string json)
    {
        var revision = ++_placementRevision;
        var wanted = new List<(string Uid, string Asset, JsonElement Placement)>();
        using (var document = JsonDocument.Parse(json))
            foreach (var p in document.RootElement.EnumerateArray())
                if (Text(p, "uid") is { } uid && Text(p, "asset") is { } asset)
                    wanted.Add((uid, asset, p.Clone()));
        // The first map fills an empty garden object by object, nearest to the player first, so what is around the player
        // blocks as soon as its own model arrives. Later maps replace the drawn set at once, without a gap.
        var filling = _placements.Count == 0;
        wanted = [.. wanted.OrderBy(item => PlayerDistance(item.Placement))];
        foreach (var (_, asset, _) in wanted)
            if (asset != "prop.lantern") _ = AssetAsync(asset);
        var loaded = new List<(string Uid, Node Node)>();
        var lanterns = new List<(string Uid, JsonElement Placement)>();
        var stoneLanterns = new List<(Node Node, JsonElement Placement)>();
        foreach (var (uid, asset, placement) in wanted)
        {
            if (asset == "prop.lantern")
            {
                lanterns.Add((uid, placement));
                continue;
            }
            var source = await AssetAsync(asset);
            // A newer map arrived while assets loaded: it replaces this one.
            if (revision != _placementRevision) return;
            if (source is null) continue;
            var node = Place(source, _workshopSizes.GetValueOrDefault(asset, WorldAssetCanon.Size(asset)), placement);
            if (asset == StoneLanternAsset) stoneLanterns.Add((node, placement));
            if (filling) Show(uid, asset, node);
            else loaded.Add((uid, node));
        }
        if (!filling)
        {
            foreach (var node in _placements.Values) Scene.Nodes.Remove(node);
            _placements.Clear();
            _placementShapes.Clear();
        }
        _lanterns.Clear();
        foreach (var (uid, placement) in lanterns) loaded.Add((uid, PlaceLantern(placement)));
        foreach (var (node, placement) in stoneLanterns) LightStoneLantern(node, placement);
        foreach (var (uid, node) in loaded) _placements[uid] = Scene.Add(node);
        _placementAssets.Clear();
        foreach (var (uid, asset, _) in wanted) _placementAssets[uid] = asset;
        // The ground may have been reshaped while the assets loaded.
        GroundPlacements();
        HideCollectedPlacements();
    }

    // How far each loaded asset reaches where it touches the ground, at scale 1 (GraphicsScatterSet.FootOf).
    private readonly Dictionary<Scene, double> _placementFeet = [];

    private double PlacementFoot(string asset)
    {
        if (asset == "prop.lantern") return LanternFoot;
        if (!AssetLoaded(asset)) return 0;
        var source = _assets[asset].Result!;
        if (!_placementFeet.TryGetValue(source, out var foot))
            _placementFeet[source] = foot = GraphicsScatterSet.FootOf(
                BakePrototype(source, _workshopSizes.GetValueOrDefault(asset, WorldAssetCanon.Size(asset)), asset));
        return foot;
    }

    // Placements without a height of their own stand on the ground, also after it is reshaped. As with the scattered
    // plants, they rest on the lowest ground under their foot, so a slope shows no gap on its low side.
    private void GroundPlacements()
    {
        foreach (var (uid, node) in _placements) GroundPlacement(uid, node);
    }

    private void GroundPlacement(string uid, Node node)
    {
        if (!_placementList.TryGetValue(uid, out var placement) ||
            placement["y"] is JsonValue value && value.TryGetValue<double>(out var y) && y != 0) return;
        var place = node.Translation;
        var reach = _placementAssets.TryGetValue(uid, out var asset) ? PlacementFoot(asset) * Math.Max(node.Scale.X, node.Scale.Z) : 0;
        var grounded = place with { Y = (float)(GraphicsScatterSet.Lowest(GroundHeight, place.X, -place.Z, reach) - .02) };
        if (grounded != place) node.Translation = grounded;
    }

    private void Show(string uid, string asset, Node node)
    {
        node.Visible = !_collected.Contains("placed:" + uid);
        _placements[uid] = Scene.Add(node);
        _placementAssets[uid] = asset;
        GroundPlacement(uid, node);
        _obstaclesDirty = true;
    }

    private double PlayerDistance(JsonElement placement)
    {
        var distance = double.Hypot(Number(placement, "x") - _sim.X, Number(placement, "z") - _sim.Z);
        return double.IsNaN(distance) ? double.MaxValue : distance;
    }

    // The engine and Babylon.js are left-handed and Babylon.js turns glTF content half a turn when it converts it; in
    // this mirrored scene that leaves a half turn under the placement's own yaw (see the plan, checkpoint 4).
    private Node Place(Scene source, double size, JsonElement p)
    {
        var parameters = p.TryGetProperty("parameters", out var values) ? values : default;
        double Parameter(string name) =>
            parameters.ValueKind == JsonValueKind.Object && parameters.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number
                ? v.GetDouble() : double.NaN;
        // The prototype is normalized as in the Babylon.js game (WorldAssetCanon): largest side = canonical size, base centred.
        var bounds = source.ComputeBounds();
        var canon = WorldAssetCanon.Normalize(size, bounds.Min.X, bounds.Min.Y, bounds.Min.Z, bounds.Max.X, bounds.Max.Y, bounds.Max.Z);
        var transform = WorldPlacementTransform.Resolve(Number(p, "scale"), Number(p, "rot"), Parameter("scaleX"), Parameter("scaleY"),
            Parameter("scaleZ"), Parameter("heightM"), Parameter("tintRgb"), Parameter("rotationY"), (bounds.Max.Y - bounds.Min.Y) * canon[0]);
        double x = Number(p, "x"), z = Number(p, "z"), y = Number(p, "y");
        var ground = double.IsFinite(y) && y != 0 ? y : GroundHeight(x, z);
        var node = new Node("place-" + Text(p, "uid"))
        {
            Translation = ToGraphics(x, ground - .02, z),
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-transform[3]),
            Scale = new((float)transform[0], (float)transform[1], (float)transform[2]),
        };
        var turned = node.AddChild(new Node("handedness") { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) });
        var normalized = turned.AddChild(new Node("canon")
        {
            Translation = new((float)canon[1], (float)canon[2], (float)canon[3]),
            Scale = new Vector3((float)canon[0]),
        });
        foreach (var root in source.Nodes) normalized.AddChild(Clone(root, (int)transform[4]));
        return node;
    }

    private Node Clone(Node source, int tint)
    {
        var copy = new Node(source.Name)
        {
            Translation = source.Translation, Rotation = source.Rotation, Scale = source.Scale, Visible = source.Visible,
            Mesh = source.Mesh is { } mesh && tint != WorldPlacementTransform.White ? Tinted(mesh, tint) : source.Mesh,
        };
        foreach (var child in source.Children) copy.AddChild(Clone(child, tint));
        return copy;
    }

    private Task<Scene?> AssetAsync(string id)
    {
        if (!_assets.TryGetValue(id, out var task)) _assets[id] = task = LoadAssetAsync(id);
        return task;
    }

    private async Task<Scene?> LoadAssetAsync(string id)
    {
        if (AssetBase is null) return null;
        _http ??= new HttpClient { BaseAddress = new Uri(AssetBase) };
        _catalog ??= LoadCatalogAsync(_http);
        try
        {
            if (!(await _catalog).TryGetValue(id, out var entry)) return null;
            var bytes = await _http.GetByteArrayAsync(entry.File + "?h=" + entry.Sha256);
            // Bytes that do not match the signed catalog are refused, as in the Babylon.js game.
            if (!Convert.ToHexStringLower(SHA256.HashData(bytes)).Equals(entry.Sha256, StringComparison.Ordinal)) return null;
            var scene = GltfReader.Read(bytes);
            if (id == ShrubAsset) await DressShrubAsync(scene);
            GraphicsFoliageWind.Apply(id, scene);
            return scene;
        }
        catch (Exception ex) when (ex is HttpRequestException or InvalidDataException or JsonException) { return null; }
    }

    private static async Task<Dictionary<string, (string, string)>> LoadCatalogAsync(HttpClient http)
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

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
