using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Shared placements use signed catalog assets, registered workshop models and garden lanterns.
    // The engine holds where each one stands and what it blocks, and says which to stand, hide, move and remove
    // (WorldPlacementLayer); the nodes only draw it.
    private WorldPlacementLayer<Node>? _placementLayer;
    private WorldPlacementLayer<Node> Placements =>
        _placementLayer ??= new(_garden.Placed, StandPlacement, MovePlacement, ShowPlacement, DropPlacement);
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
    internal int PlacementCount => Placements.Drawn.Count;

    private static void StandPlacement(Node node, WorldPlacedObject placed)
    {
        MovePlacement(node, placed.Translation, placed.Rotation);
        node.Scale = placed.Scale;
        node.Visible = placed.Shown;
    }

    private static void MovePlacement(Node node, Vector3 translation, Quaternion rotation) =>
        (node.Translation, node.Rotation) = (translation, rotation);

    private static void ShowPlacement(Node node, bool shown) => node.Visible = shown;

    private void DropPlacement(Node node) => Scene.Nodes.Remove(node);

    private void HideCollectedPlacements()
    {
        Placements.Hide(_garden.Scatters.Collected);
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
        var stoneLanterns = new List<(Node Node, WorldLantern Lantern)>();
        var current = await WorldPlacementLoading.RunAsync(json, _library, _garden, _sim.X, _sim.Z, GroundHeight, replaced =>
        {
            if (replaced) Placements.Clear();
            _lanterns.Clear();
        }, model =>
        {
            var lantern = WorldLantern.Of(model.Request.Asset, model.Request.Placement);
            var node = model is { Source: { } source, Canon: { } canon } ? DrawModel(source, canon, model.Tint) : DrawLantern(lantern!);
            node.Name = "place-" + model.Request.Uid;
            Placements.Add(model.Request.Uid, Scene.Add(node));
            if (model.Source is not null && lantern is not null) stoneLanterns.Add((node, lantern));
        });
        if (!current) return;
        foreach (var (node, lantern) in stoneLanterns) LightStoneLantern(node, lantern);
        // The ground may have been reshaped while the assets loaded.
        Placements.Ground(GroundHeight);
        HideCollectedPlacements();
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

    private static double Number(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetDouble() : double.NaN;
}
