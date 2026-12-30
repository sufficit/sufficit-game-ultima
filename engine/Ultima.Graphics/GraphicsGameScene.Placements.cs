using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Shared placements use signed catalog assets, registered workshop models and garden lanterns.
    // The engine holds where each one stands and what it blocks; the nodes only draw it.
    private readonly Dictionary<string, Node> _placements = new(StringComparer.Ordinal);
    private readonly WorldModelLibrary _library;
    private HttpClient? _http;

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

    // A collected placement stays in the map until the server removes it; meanwhile it is not drawn.
    private void HideCollectedPlacements()
    {
        _garden.Placed.Refresh(_garden.Scatters.Collected);
        foreach (var (uid, node) in _placements) node.Visible = _garden.Placed.All[uid].Shown;
        _garden.Touch();
    }

    /// <summary>
    /// Replaces the placed objects with the map's placements (server JSON array). Assets load once and every placement
    /// clones the asset's nodes, sharing meshes and materials.
    /// </summary>
    internal Task SetPlacementsAsync(string json)
    {
        _placementList.Read(json);
        return DrawPlacementsAsync(json);
    }

    // The engine loads the models and stands each object (WorldPlacementLoading); this only draws them.
    private async Task DrawPlacementsAsync(string json)
    {
        var stoneLanterns = new List<(Node Node, JsonElement Placement)>();
        var current = await WorldPlacementLoading.RunAsync(json, _library, _garden, _sim.X, _sim.Z, GroundHeight, replaced =>
        {
            if (replaced)
            {
                foreach (var node in _placements.Values) Scene.Nodes.Remove(node);
                _placements.Clear();
            }
            _lanterns.Clear();
        }, model =>
        {
            var node = model is { Source: { } source, Canon: { } canon } ? DrawModel(source, canon, model.Tint) : DrawLantern(model.Request.Placement);
            node.Name = "place-" + model.Request.Uid;
            node.Translation = model.Placed.Translation;
            node.Rotation = model.Placed.Rotation;
            node.Scale = model.Placed.Scale;
            node.Visible = model.Placed.Shown;
            _placements[model.Request.Uid] = Scene.Add(node);
            if (model.Request.Asset == StoneLanternAsset) stoneLanterns.Add((node, model.Request.Placement));
        });
        if (!current) return;
        foreach (var (node, placement) in stoneLanterns) LightStoneLantern(node, placement);
        // The ground may have been reshaped while the assets loaded.
        GroundPlacements();
        HideCollectedPlacements();
    }

    // Placements without a height of their own stand on the ground, also after it is reshaped.
    private void GroundPlacements()
    {
        foreach (var (uid, node) in _placements)
        {
            var placed = _garden.Placed.All[uid];
            if (placed.Ground(GroundHeight)) node.Translation = placed.Translation;
        }
    }

    // The engine and Babylon.js are left-handed and Babylon.js turns glTF content half a turn when it converts it; in
    // this mirrored scene that leaves a half turn under the placement's own yaw (see the plan, checkpoint 4).
    private Node DrawModel(Scene source, double[] canon, int tint)
    {
        var node = new Node("place");
        var turned = node.AddChild(new Node("handedness") { Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI) });
        var normalized = turned.AddChild(new Node("canon")
        {
            Translation = new((float)canon[1], (float)canon[2], (float)canon[3]),
            Scale = new Vector3((float)canon[0]),
        });
        foreach (var root in source.Nodes) normalized.AddChild(Clone(root, tint));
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
