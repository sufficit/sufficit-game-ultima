using System.Globalization;
using System.Numerics;
using System.Text;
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
    private const double GuideX = 0, GuideZ = -14;

    private readonly List<(NodeInstances Current, Vector3[] Translations, Quaternion[] Rotations, Vector3[] Scales, int Cut)> _scatters = [];

    /// <summary>Scattered copies hidden inside carves, for the measurement probe.</summary>
    internal int SceneryCut { get; private set; }

    /// <summary>Scattered copies placed (drawn or hidden by a carve), for the measurement probe.</summary>
    internal int SceneryCount { get; private set; }

    /// <summary>Loads and scatters the standard scenery assets; each appears as soon as its file arrives.</summary>
    internal async Task ScatterSceneryAsync()
    {
        foreach (var id in WorldSceneryPlan.Standard)
            if (await AssetAsync(id) is { } source) Scene.Add(ScatterNode(source, id));
    }

    private Node ScatterNode(Scene source, string id) => new("scatter-" + id)
    {
        Mesh = BakePrototype(source, WorldAssetCanon.Size(id), WorldSceneryPlan.SeedId(id)),
        Instances = Scatter("instances", WorldSceneryPlan.SeedId(id), WorldSceneryPlan.Settings(id), id),
    };

    // Runs one scatter (kind: instances or tree) with the engine's plan and returns its instances. settings is
    // [count, min scale, max scale, max altitude, max slope, sink, min radius], NaN where the kind's default applies.
    private NodeInstances Scatter(string kind, string seedId, double[] settings, string key)
    {
        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.Fill(plan, kind, seedId, settings[0], settings[6], settings[3], settings[4], settings[1], settings[2], settings[5]);
        double state = plan[0], total = plan[1], remaining = plan[2];
        var translations = new List<Vector3>();
        var rotations = new List<Quaternion>();
        var scales = new List<Vector3>();
        // The same resumable loop as the Babylon.js placer: batches until the count or the attempt budget runs out.
        while (translations.Count < total && remaining > 0)
        {
            var values = BrowserExports.ScatterBatch(state, (int)Math.Min(TerrainScatter.Batch, total - translations.Count), (int)remaining,
                plan[9] == 1, plan[10] == 1, GuideX, GuideZ, plan[3], plan[4], plan[5], plan[6], plan[7], plan[8]);
            (state, remaining) = (values[0], values[1]);
            var last = 3 + (int)values[2] * 6;
            if (last == 3) break;
            for (var i = 3; i < last; i += 6)
            {
                if (translations.Count == 0) _firstScatter[key] = values[i..(i + 6)];
                translations.Add(ToGraphics(values[i], values[i + 1], values[i + 2]));
                scales.Add(new((float)values[i + 3], (float)values[i + 4], (float)values[i + 3]));
                rotations.Add(Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-values[i + 5]));
            }
        }
        SceneryCount += translations.Count;
        var set = (Translations: translations.ToArray(), Rotations: rotations.ToArray(), Scales: scales.ToArray());
        var instances = Visible(set.Translations, set.Rotations, set.Scales, out var cut);
        SceneryCut += cut;
        _scatters.Add((instances, set.Translations, set.Rotations, set.Scales, cut));
        return instances;
    }

    // The copies outside every carve: scenery inside an excavation is hidden, as the Babylon.js game hides it.
    private static NodeInstances Visible(Vector3[] translations, Quaternion[] rotations, Vector3[] scales, out int cut)
    {
        var keep = Enumerable.Range(0, translations.Length)
            .Where(i => !BrowserExports.WorldCutsScenery(translations[i].X, -translations[i].Z)).ToArray();
        cut = translations.Length - keep.Length;
        return cut == 0
            ? new NodeInstances(translations, rotations, scales)
            : new NodeInstances(Array.ConvertAll(keep, i => translations[i]), Array.ConvertAll(keep, i => rotations[i]), Array.ConvertAll(keep, i => scales[i]));
    }

    // After the world's edits change: every scatter whose hidden copies changed gets a new instance list.
    private void CutScenery()
    {
        for (var i = 0; i < _scatters.Count; i++)
        {
            var set = _scatters[i];
            var instances = Visible(set.Translations, set.Rotations, set.Scales, out var cut);
            if (cut == set.Cut) continue;
            foreach (var node in Scene.Nodes)
                if (ReferenceEquals(node.Instances, set.Current)) node.Instances = instances;
            SceneryCut += cut - set.Cut;
            _scatters[i] = (instances, set.Translations, set.Rotations, set.Scales, cut);
        }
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
            json.Append('"').Append(id).Append("\":[")
                .Append(string.Join(',', values.Select(v => v.ToString("0.#####", CultureInfo.InvariantCulture)))).Append(']');
        }
        return json.Append('}').ToString();
    }
}
