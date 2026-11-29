using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal static partial class GarmentBake
{
    private static void BakeFabric(Glb glb, JsonNode primitive, string name, Vector3[] points)
    {
        var attributes = primitive["attributes"]!;
        // This layout identifies the tint baked by this tool. Keep imported UV and color
        // authoring intact when a future garment provides its own fabric surface.
        const string tag = "ultimaFabricTint";
        var extras = primitive["extras"] as JsonObject;
        var existing = attributes["COLOR_0"]?.GetValue<int>();
        if (attributes["TEXCOORD_0"] is not null ||
            (existing is not null && extras?[tag]?.GetValue<bool>() != true))
            return;

        var indices = glb.ReadTriangleIndices(primitive["indices"]!.GetValue<int>());
        var distance = DistanceFromOpenings(points, indices);
        var tones = new byte[points.Length];
        for (var vertex = 0; vertex < points.Length; vertex++)
        {
            var point = points[vertex];
            // The boundary band follows real sewn openings rather than their projection.
            // Vary broad fabric tone in bind space so the detail moves with the skinned mesh.
            var band = 1 - Ease(distance[vertex] / .041);
            var mottling = Math.Sin(point.X * 24 + point.Y * 17) *
                           Math.Sin(point.Z * 27 - point.Y * 11);
            tones[vertex] = (byte)Math.Round(248 + mottling * 5 - band * 44);
        }
        attributes["COLOR_0"] = glb.SetFabricTint(tones, existing);
        if (extras is null)
        {
            extras = new JsonObject();
            primitive["extras"] = extras;
        }
        extras[tag] = true;

        var material = glb.Metadata["materials"]![primitive["material"]!.GetValue<int>()]!;
        material["pbrMetallicRoughness"]!["roughnessFactor"] = name == "outfit-trousers" ? .92 : .97;
    }

    /// <summary>Shortest rest-mesh edge distance in metres from any open garment edge.</summary>
    private static float[] DistanceFromOpenings(Vector3[] points, int[] indices)
    {
        var edgeUses = new Dictionary<(int A, int B), int>();
        for (var i = 0; i < indices.Length; i += 3)
        {
            CountEdge(indices[i], indices[i + 1]);
            CountEdge(indices[i + 1], indices[i + 2]);
            CountEdge(indices[i + 2], indices[i]);
        }

        var neighbors = points.Select(_ => new List<int>()).ToArray();
        var distance = points.Select(_ => float.PositiveInfinity).ToArray();
        var pending = new PriorityQueue<int, float>();
        foreach (var ((a, b), uses) in edgeUses)
        {
            neighbors[a].Add(b);
            neighbors[b].Add(a);
            if (uses == 1)
            {
                Seed(a);
                Seed(b);
            }
        }
        while (pending.TryDequeue(out var vertex, out var cost))
        {
            if (distance[vertex] != cost || cost >= .041f) continue;
            foreach (var neighbor in neighbors[vertex])
            {
                var next = cost + Vector3.Distance(points[vertex], points[neighbor]);
                if (next >= distance[neighbor]) continue;
                distance[neighbor] = next;
                pending.Enqueue(neighbor, next);
            }
        }
        return distance;

        void CountEdge(int a, int b)
        {
            var edge = (Math.Min(a, b), Math.Max(a, b));
            edgeUses[edge] = edgeUses.GetValueOrDefault(edge) + 1;
        }

        void Seed(int vertex)
        {
            if (distance[vertex] == 0) return;
            distance[vertex] = 0;
            pending.Enqueue(vertex, 0);
        }
    }
}
