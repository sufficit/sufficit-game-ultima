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
        var mesh = BakePrototype(source, WorldAssetCanon.Size(id), WorldSceneryPlan.SeedId(id));
        var node = new Node("scatter-" + id)
        {
            Mesh = mesh,
            Instances = Scatter("instances", WorldSceneryPlan.SeedId(id), WorldSceneryPlan.Settings(id), id, $"catalog:{WorldSceneryPlan.SeedId(id)}:", id,
                WorldObstacleRules.IsSolid(id) ? GraphicsObstacleShape.From(mesh) : null, foot: GraphicsScatterSet.FootOf(mesh)),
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
        double state = plan[0], total = plan[1], remaining = plan[2];
        var translations = new List<Vector3>();
        var rotations = new List<Quaternion>();
        var scales = new List<Vector3>();
        // The same resumable loop as the Babylon.js placer: batches until the count or the attempt budget runs out.
        var values = new double[TerrainScatter.Header + TerrainScatter.Batch * TerrainScatter.Channels];
        while (translations.Count < total && remaining > 0)
        {
            TerrainScatter.Fill(values, _world.Ground.Surface, (uint)state, (int)Math.Min(TerrainScatter.Batch, total - translations.Count), (int)remaining,
                plan[9] == 1, plan[10] == 1, GuideX, GuideZ, plan[3], plan[4], plan[5], plan[6], plan[7], plan[8]);
            (state, remaining) = (values[0], values[1]);
            var last = 3 + (int)values[2] * 6;
            if (last == 3) break;
            for (var i = 3; i < last; i += 6)
            {
                if (translations.Count == 0) _firstScatter[key] = values[i..(i + 6)];
                translations.Add(ToGraphics(values[i], values[i + 1] - bottom * values[i + 4], values[i + 2]));
                scales.Add(new((float)values[i + 3], (float)values[i + 4], (float)values[i + 3]));
                rotations.Add(Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-values[i + 5]));
            }
        }
        SceneryCount += translations.Count;
        var set = new GraphicsScatterSet(idPrefix, asset, translations.ToArray(), rotations.ToArray(), scales.ToArray(), shape, radius, cameraShape, foot);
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

    // One mesh in prototype space: every node's geometry moved by its world matrix, the WorldAssetCanon normalization
    // and the half turn that converts the glTF content (see Place). Materials are shared with the source.
    private static Mesh BakePrototype(Scene source, double size, string name)
    {
        var bounds = source.ComputeBounds();
        var canon = WorldAssetCanon.Normalize(size, bounds.Min.X, bounds.Min.Y, bounds.Min.Z, bounds.Max.X, bounds.Max.Y, bounds.Max.Z);
        var toPrototype = Matrix4x4.CreateScale((float)canon[0]) *
            Matrix4x4.CreateTranslation((float)canon[1], (float)canon[2], (float)canon[3]) * Matrix4x4.CreateRotationY(MathF.PI);
        var mesh = new Mesh { Name = name };
        foreach (var node in source.Traverse())
        {
            if (node.Mesh is null) continue;
            var matrix = node.WorldMatrix * toPrototype;
            Matrix4x4.Invert(matrix, out var inverse);
            var normalMatrix = Matrix4x4.Transpose(inverse);
            foreach (var primitive in node.Mesh.Primitives)
            {
                var baked = new MeshPrimitive
                {
                    Topology = primitive.Topology,
                    Positions = Array.ConvertAll(primitive.Positions, p => Vector3.Transform(p, matrix)),
                    Normals = primitive.Normals is { } normals
                        ? Array.ConvertAll(normals, n => Vector3.Normalize(Vector3.TransformNormal(n, normalMatrix))) : null,
                    Tangents = primitive.Tangents is { } tangents
                        ? Array.ConvertAll(tangents, t => new Vector4(Vector3.Normalize(Vector3.TransformNormal(new(t.X, t.Y, t.Z), matrix)), t.W)) : null,
                    Colors = primitive.Colors,
                    Indices = primitive.Indices,
                    Material = primitive.Material,
                };
                baked.TexCoords.AddRange(primitive.TexCoords);
                mesh.Primitives.Add(baked);
            }
        }
        return mesh;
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
