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

    private readonly List<GraphicsScatterSet> _scatters = [];
    private readonly HashSet<string> _collected = new(StringComparer.Ordinal);

    /// <summary>Scattered copies not drawn (inside a carve or collected), for the measurement probe.</summary>
    internal int SceneryCut => _scatters.Sum(set => set.Hidden);

    /// <summary>Scattered copies placed (drawn or hidden by a carve), for the measurement probe.</summary>
    internal int SceneryCount { get; private set; }

    /// <summary>Loads and scatters the standard scenery assets; each appears as soon as its file arrives.</summary>
    internal async Task ScatterSceneryAsync()
    {
        _ = LoadLawnAsync();
        foreach (var id in WorldSceneryPlan.Standard)
            if (await AssetAsync(id) is { } source) Scene.Add(ScatterNode(source, id));
    }

    private Node ScatterNode(Scene source, string id)
    {
        var mesh = ModelPrototype.Bake(source, WorldAssetCanon.Size(id), WorldSceneryPlan.SeedId(id));
        var node = new Node("scatter-" + id)
        {
            Mesh = mesh,
            Instances = Scatter("instances", WorldSceneryPlan.SeedId(id), WorldSceneryPlan.Settings(id), id, $"catalog:{WorldSceneryPlan.SeedId(id)}:", id,
                WorldObstacleRules.IsSolid(id) ? GraphicsObstacleShape.From(mesh) : null, foot: ModelPrototype.FootOf(mesh)),
        };
        PrepareShrubs(id, node, mesh);
        RainSplashes.Register(mesh, _scatters[^1]);
        return node;
    }

    // Runs one scatter (kind: instances or tree) with the engine's plan and returns its instances. settings is
    // [count, min scale, max scale, max altitude, max slope, sink, min radius], NaN where the kind's default applies.
    // idPrefix plus a copy's index is its resource id for collecting.
    private NodeInstances Scatter(string kind, string seedId, double[] settings, string key, string idPrefix, string asset,
        ObstacleShape? shape = null, double radius = 0, ObstacleShape? cameraShape = null, double foot = 0)
    {
        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.Fill(plan, kind, seedId, settings[0], settings[6], settings[3], settings[4], settings[1], settings[2], settings[5]);
        return Scatter(plan, key, idPrefix, asset, shape, radius, 0, cameraShape, foot);
    }

    // The small stones a player can lift: copies of a boulder mesh at hand size, resting on their lowest point.
    private NodeInstances ScatterLooseStones(Mesh mesh, string name, string asset)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions) (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
        var size = max - min;
        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.LooseStones(plan, name, Math.Max(size.X, Math.Max(size.Y, size.Z)));
        return Scatter(plan, name, $"scenery:{name}:", asset, GraphicsObstacleShape.From(mesh), 0, min.Y);
    }

    // bottom is the mesh's lowest point when the copies rest on it, or 0 to stand them on their origin.
    private NodeInstances Scatter(ReadOnlySpan<double> plan, string key, string idPrefix, string asset,
        ObstacleShape? shape, double radius, double bottom, ObstacleShape? cameraShape = null, double foot = 0)
    {
        var values = TerrainScatter.All(plan, _world.Ground.Surface, GuideX, GuideZ);
        var count = values.Length / TerrainScatter.Channels;
        if (count > 0) _firstScatter[key] = values[..TerrainScatter.Channels];
        var (translations, rotations, scales) = (new Vector3[count], new Quaternion[count], new Vector3[count]);
        for (var (copy, i) = (0, 0); copy < count; copy++, i += TerrainScatter.Channels)
        {
            translations[copy] = ToGraphics(values[i], values[i + 1] - bottom * values[i + 4], values[i + 2]);
            scales[copy] = new((float)values[i + 3], (float)values[i + 4], (float)values[i + 3]);
            rotations[copy] = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-values[i + 5]);
        }
        SceneryCount += count;
        var set = new GraphicsScatterSet(idPrefix, asset, translations, rotations, scales, shape, radius, cameraShape, foot);
        set.Ground(GroundHeight);
        // The map may have arrived before this asset: its moved copies start where the players left them.
        foreach (var (id, place) in _relocations) set.Relocate(id, place.Translation, place.Rotation);
        set.Settle(GroundHeight);
        set.Refresh(HidesCopy);
        _scatters.Add(set);
        _obstaclesDirty = true;
        return set.Current;
    }

    // A copy is not drawn inside an excavation or once collected, as the Babylon.js game hides it. A copy a player
    // put down stays drawn there, even over an excavation.
    private bool HidesCopy(double x, double z, string id, bool moved) =>
        _collected.Contains(id) || !moved && _world.Ground.Edits.CutsScenery(x, z);

    private void CutScenery()
    {
        foreach (var set in _scatters)
        {
            set.Ground(GroundHeight);
            set.Refresh(HidesCopy);
        }
        GroundPlacements();
        HideCollectedRoofs();
        _obstaclesDirty = true;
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
