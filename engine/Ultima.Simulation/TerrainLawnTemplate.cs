namespace Ultima.Terrain;

// The authored lawn strip prepared for tiling (ported from game-lawn.js): only the leaf blades of the pinned atlas,
// each blade tightened around its lowest vertex, with the scale that maps the strip to 1.55 by 1 by 1.05 m.
internal sealed class TerrainLawnTemplate
{
    // The first eight columns of the pinned LOD2 atlas hold the bright leaf blades.
    private const double LeafAtlasLimit = .405;

    internal required double[] Positions { get; init; }
    internal required int[] Anchors { get; init; }
    internal required float[] Uvs { get; init; }
    internal required int[] Indices { get; init; }
    internal required double[] Scale { get; init; }
    internal required double[] Center { get; init; }

    internal static TerrainLawnTemplate From(ReadOnlySpan<double> source, ReadOnlySpan<double> atlas, ReadOnlySpan<int> triangles)
    {
        var positions = new List<double>();
        var uvs = new List<float>();
        var indices = new List<int>();
        var remap = new Dictionary<int, int>();
        var seams = new Dictionary<(double, double, double), int>();
        var parents = new List<int>();
        double[] minimum = [double.PositiveInfinity, double.PositiveInfinity, double.PositiveInfinity];
        double[] maximum = [double.NegativeInfinity, double.NegativeInfinity, double.NegativeInfinity];
        for (var t = 0; t + 2 < triangles.Length; t += 3)
        {
            int a = triangles[t], b = triangles[t + 1], c = triangles[t + 2];
            if (atlas[a * 2] > LeafAtlasLimit || atlas[b * 2] > LeafAtlasLimit || atlas[c * 2] > LeafAtlasLimit) continue;
            foreach (var i in (ReadOnlySpan<int>)[a, b, c])
            {
                if (!remap.TryGetValue(i, out var vertex))
                {
                    vertex = positions.Count / 3;
                    remap[i] = vertex;
                    var key = (source[i * 3], source[i * 3 + 1], source[i * 3 + 2]);
                    parents.Add(seams.TryGetValue(key, out var seam) ? seam : vertex);
                    seams.TryAdd(key, vertex);
                    for (var axis = 0; axis < 3; axis++)
                    {
                        var value = source[i * 3 + axis];
                        positions.Add(value);
                        minimum[axis] = Math.Min(minimum[axis], value);
                        maximum[axis] = Math.Max(maximum[axis], value);
                    }
                    uvs.Add((float)atlas[i * 2]);
                    uvs.Add((float)atlas[i * 2 + 1]);
                }
                indices.Add(vertex);
            }
            var parent = RootOf(parents, indices[^3]);
            parents[RootOf(parents, indices[^2])] = parent;
            parents[RootOf(parents, indices[^1])] = parent;
        }
        if (indices.Count == 0) throw new InvalidOperationException("Lawn atlas has no leaf blades");
        var points = positions.ToArray();
        var anchors = ShortenLeafReach(points, parents);
        double[] size = [1.55, 1, 1.05];
        return new()
        {
            Positions = points,
            Anchors = anchors,
            Uvs = [.. uvs],
            Indices = [.. indices],
            Scale = [size[0] / (maximum[0] - minimum[0]), size[1] / (maximum[1] - minimum[1]), size[2] / (maximum[2] - minimum[2])],
            Center = [(minimum[0] + maximum[0]) / 2, minimum[1], (minimum[2] + maximum[2]) / 2],
        };
    }

    private static int RootOf(List<int> parents, int vertex)
    {
        while (parents[vertex] != vertex)
        {
            parents[vertex] = parents[parents[vertex]];
            vertex = parents[vertex];
        }
        return vertex;
    }

    // Tightens each blade around its base while keeping the strip's root distribution. Anchors are position offsets.
    private static int[] ShortenLeafReach(double[] positions, List<int> parents)
    {
        var bases = new Dictionary<int, int>();
        for (var i = 0; i < parents.Count; i++)
        {
            var group = RootOf(parents, i);
            var at = i * 3;
            if (!bases.TryGetValue(group, out var lowest) || positions[at + 1] < positions[lowest + 1]) bases[group] = at;
        }
        var anchors = new int[parents.Count];
        for (var i = 0; i < anchors.Length; i++) anchors[i] = bases[RootOf(parents, i)];
        for (var i = 0; i < anchors.Length; i++)
        {
            int origin = anchors[i], at = i * 3;
            positions[at] = positions[origin] + (positions[at] - positions[origin]) * .52;
            positions[at + 2] = positions[origin + 2] + (positions[at + 2] - positions[origin + 2]) * .52;
        }
        return anchors;
    }
}
