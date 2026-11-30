using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Effects;

namespace Ultima.Pages;

/// <summary>Preview-only wind shapes and rain contacts, derived from the verified model.</summary>
internal sealed partial class PreviewCanopy
{
    private readonly List<float[]> _weights = [];
    private readonly List<object[]> _fallbackShapes = [];
    private float _wetness;
    private double _time;

    internal PreviewCanopy(Scene scene, bool native)
    {
        var bounds = scene.ComputeBounds();
        if (bounds.IsEmpty) return;
        var seen = new HashSet<MeshPrimitive>();
        foreach (var node in scene.Traverse())
        {
            if (node.Mesh is not { } mesh) continue;
            var foliage = mesh.Primitives.Where(p => p.Material is { DoubleSided: true, AlphaMode: not AlphaMode.Opaque }
                && p.Topology == PrimitiveTopology.Triangles).ToArray();
            if (foliage.Length == 0) continue;
            if (native)
            {
                var weights = new float[2];
                node.MorphWeights = weights;
                _weights.Add(weights);
            }
            foreach (var leaf in foliage)
            {
                if (!seen.Add(leaf)) continue;
                var (a, b) = FoliageResponse.BuildShapes(leaf);
                if (native)
                {
                    leaf.Targets.Add(new MorphTarget { Positions = a });
                    leaf.Targets.Add(new MorphTarget { Positions = b });
                }
                _fallbackShapes.Add([leaf.Material!.Name ?? "", Flatten(a), Flatten(b)]);
            }
        }
        if (seen.Count == 0) return;
        SampleContacts(scene, bounds, seen);
        if (native) CreateSplashes(scene);
    }

    internal object[][] FallbackShapes => [.. _fallbackShapes];
    internal float[] FallbackContacts => Flatten(_contacts);

    internal void Advance(Scene scene, bool wind, bool rain, double seconds)
    {
        var step = (float)Math.Min(seconds, .05);
        _time += step;
        // The preview compresses wetting time so the material response can be compared in seconds.
        _wetness = FoliageResponse.AdvanceWetness(_wetness, rain ? 1 : 0, step, .29f, .16f, .92f);
        scene.Weather.Wetness = _wetness;
        var time = (float)(_time % 3600);
        var a = (wind ? .7f * MathF.Sin(3.7f * time) + .17f * MathF.Sin(8.1f * time) : 0)
            + (rain ? .19f * MathF.Sin(10.3f * time) * MathF.Pow(MathF.Max(0, MathF.Sin(4.2f * time)), 3) : 0);
        var b = (wind ? .68f * MathF.Cos(4.9f * time) : 0)
            + (rain ? .16f * MathF.Sin(13.1f * time) * MathF.Pow(MathF.Max(0, MathF.Cos(5.3f * time)), 3) : 0);
        foreach (var weights in _weights)
        {
            weights[0] = a;
            weights[1] = b;
        }
        MoveSplashes(scene, wind, rain, time);
    }

    private static float[] Flatten(IReadOnlyList<Vector3> values)
    {
        var result = new float[values.Count * 3];
        for (var i = 0; i < values.Count; i++)
            (result[3 * i], result[3 * i + 1], result[3 * i + 2]) = (values[i].X, values[i].Y, values[i].Z);
        return result;
    }
}
