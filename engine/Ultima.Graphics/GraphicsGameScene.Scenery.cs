using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Garden scenery scattered from catalog assets (WorldSceneryPlan): each asset is baked into one prototype mesh, as
    // the Babylon.js game merges it, and drawn with one instanced node. Positions, scales and yaws come from
    // TerrainScatter with the same seed, so both renderers place every copy alike.
    private readonly Dictionary<string, double[]> _firstScatter = new(StringComparer.Ordinal);

    // The garden guide stands at the default environment's position; only tree and workshop scatters read it.
    private static double GuideX => WorldCast.Current.GuideX;
    private static double GuideZ => WorldCast.Current.GuideZ;

    private readonly WorldGardenObjects<GraphicsScatterSet> _garden = new();

    /// <summary>Scattered copies not drawn (inside a carve or collected), for the measurement probe.</summary>
    internal int SceneryCut => _garden.Scatters.Hidden;

    /// <summary>Scattered copies placed (drawn or hidden by a carve), for the measurement probe.</summary>
    internal int SceneryCount => _garden.Scatters.Count;

    /// <summary>Loads and scatters the standard scenery assets; each appears as soon as its file arrives.</summary>
    internal async Task ScatterSceneryAsync()
    {
        _ = LoadLawnAsync();
        foreach (var id in WorldSceneryPlan.Standard)
            if (await AssetAsync(id) is not null && ScatterNode(id) is { } node) Scene.Add(node);
    }

    private Node? ScatterNode(string id)
    {
        if (_library.Scattered(id, WorldSceneryPlan.SeedId(id)) is not var (mesh, shape, foot)) return null;
        var node = new Node("scatter-" + id)
        {
            Mesh = mesh,
            Instances = Scatter("instances", WorldSceneryPlan.SeedId(id), WorldSceneryPlan.Settings(id), id, $"catalog:{WorldSceneryPlan.SeedId(id)}:", id,
                shape, foot: foot),
        };
        PrepareShrubs(id, node, mesh);
        RainSplashes.Register(mesh, _garden.Scatters.All[^1]);
        return node;
    }

    // Runs one scatter with the engine's plan (WorldScatterCopies.Plant) and returns its instances.
    // idPrefix plus a copy's index is its resource id for collecting.
    private NodeInstances Scatter(string kind, string seedId, double[] settings, string key, string idPrefix, string asset,
        ObstacleShape? shape = null, double radius = 0, ObstacleShape? cameraShape = null, double foot = 0) =>
        Scatter(WorldScatterCopies.Plant(kind, seedId, settings, _world.Ground.Surface, GuideX, GuideZ), key, idPrefix, asset,
            shape, radius, cameraShape, foot);

    private NodeInstances ScatterLooseStones(WorldGeneratedModel stone, string name, string asset) =>
        Scatter(stone.PlantLoose(name, _world.Ground.Surface, GuideX, GuideZ), name, $"scenery:{name}:", asset, stone.Solid, 0);

    private NodeInstances Scatter(WorldScatterCopies copies, string key, string idPrefix, string asset,
        ObstacleShape? shape, double radius, ObstacleShape? cameraShape = null, double foot = 0)
    {
        if (copies.Count > 0) _firstScatter[key] = copies.First;
        var set = new GraphicsScatterSet(idPrefix, asset, copies.Translations, copies.Rotations, copies.Scales, shape, radius,
            cameraShape, foot);
        _garden.Scatters.Add(set, GroundHeight, _world.Ground.Edits);
        _garden.Touch();
        return set.Current;
    }

    private void CutScenery()
    {
        _garden.Scatters.Refresh(GroundHeight, _world.Ground.Edits);
        GroundPlacements();
        HideCollectedRoofs();
        _garden.Touch();
    }

    // {asset: [x, y, z, scale, scale y, yaw]} of each asset's first copy, in engine coordinates, for parity tests.
    private string FirstScatterJson()
    {
        var json = new StringBuilder("{");
        foreach (var (id, values) in _firstScatter)
        {
            if (json.Length > 1) json.Append(',');
            json.Append('"').Append(JsonEncodedText.Encode(id)).Append("\":[")
                .Append(string.Join(',', values.Select(v => v.ToString("0.#####", CultureInfo.InvariantCulture)))).Append(']');
        }
        return json.Append('}').ToString();
    }
}
