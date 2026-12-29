using System.Numerics;
using System.Text.Json;
using System.Text.Json.Nodes;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Shared placements use signed catalog assets, registered workshop models and garden lanterns.
    // The engine holds where each one stands and what it blocks; the nodes only draw it.
    private readonly WorldPlacedObjects _placed = new();
    private readonly Dictionary<string, Node> _placements = new(StringComparer.Ordinal);
    private readonly WorldModelLibrary _library;
    private HttpClient? _http;
    private int _placementRevision;

    /// <summary>Base address of the site, for the asset catalog and files.</summary>
    internal string? AssetBase
    {
        get;
        set
        {
            field = value;
            _library.Http = _http = value is null ? null : new HttpClient { BaseAddress = new Uri(value) };
        }
    }

    /// <summary>Placements drawn, for the measurement probe.</summary>
    internal int PlacementCount => _placements.Count;

    // The asset of each placement, for collecting it (resource id "placed:" plus the uid).
    private readonly Dictionary<string, string> _placementAssets = new(StringComparer.Ordinal);

    // A collected placement stays in the map until the server removes it; meanwhile it is not drawn.
    private void HideCollectedPlacements()
    {
        _placed.Refresh(_scatters.Collected);
        foreach (var (uid, node) in _placements) node.Visible = _placed.All[uid].Shown;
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
        var loaded = new List<(string Uid, Node Node, ObstacleShape? Shape)>();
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
            var node = Place(source, _library.Size(asset), placement);
            if (asset == StoneLanternAsset) stoneLanterns.Add((node, placement));
            if (filling) Show(uid, asset, node);
            else loaded.Add((uid, node, null));
        }
        if (!filling)
        {
            foreach (var node in _placements.Values) Scene.Nodes.Remove(node);
            _placements.Clear();
            _placed.Clear();
        }
        _lanterns.Clear();
        foreach (var (uid, placement) in lanterns)
        {
            var (node, shape) = PlaceLantern(placement);
            loaded.Add((uid, node, shape));
        }
        foreach (var (node, placement) in stoneLanterns) LightStoneLantern(node, placement);
        _placementAssets.Clear();
        foreach (var (uid, asset, _) in wanted) _placementAssets[uid] = asset;
        foreach (var (uid, node, shape) in loaded) Hold(uid, _placementAssets[uid], node, shape);
        // The ground may have been reshaped while the assets loaded.
        GroundPlacements();
        HideCollectedPlacements();
    }

    private double PlacementFoot(string asset) => asset == "prop.lantern" ? WorldLanternShape.BaseRadius : _library.Foot(asset);

    // Hands a placement to the engine and draws it. Without a shape of its own it has the geometry of its model.
    private void Hold(string uid, string asset, Node node, ObstacleShape? shape = null)
    {
        var ownHeight = !_placementList.TryGetValue(uid, out var placement) ||
            placement["y"] is JsonValue value && value.TryGetValue<double>(out var y) && y != 0;
        _placed.Set(uid, new(asset, node.Translation, node.Rotation, node.Scale, ownHeight,
            ownHeight ? 0 : PlacementFoot(asset),
            () => shape ?? _library.Shape(asset)));
        _placements[uid] = Scene.Add(node);
    }

    // Placements without a height of their own stand on the ground, also after it is reshaped.
    private void GroundPlacements()
    {
        foreach (var (uid, node) in _placements) GroundPlacement(uid, node);
    }

    private void GroundPlacement(string uid, Node node)
    {
        var placed = _placed.All[uid];
        if (placed.Ground(GroundHeight)) node.Translation = placed.Translation;
    }

    private void Show(string uid, string asset, Node node)
    {
        _placementAssets[uid] = asset;
        Hold(uid, asset, node);
        node.Visible = _placed.All[uid].Shown = !_scatters.Collected.Contains("placed:" + uid);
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

    private Task<Scene?> AssetAsync(string id) => _library.LoadAsync(id);

    private Task DressModelAsync(string id, Scene source) =>
        id == ShrubAsset ? DressShrubAsync(source) : Task.CompletedTask;

    private static string? Text(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
