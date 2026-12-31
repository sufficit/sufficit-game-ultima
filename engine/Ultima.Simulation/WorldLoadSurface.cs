using System.Numerics;

namespace Ultima.Terrain;

/// <summary>The triangles of a load the palms can rest on, in the load's own space and engine axes.</summary>
internal sealed record WorldLoadSurface(double[] Vertices, int[] Indices)
{
    /// <summary>
    /// Joins the parts of a model given in renderer axes (Z mirrored). A part without indices lists its triangles in
    /// order. Returns null when the model has no triangle.
    /// </summary>
    internal static WorldLoadSurface? Of(IEnumerable<(Vector3[] Points, uint[]? Indices)> parts)
    {
        var vertices = new List<double>();
        var indices = new List<int>();
        foreach (var (points, listed) in parts)
        {
            var first = vertices.Count / 3;
            foreach (var point in points) vertices.AddRange([point.X, point.Y, -point.Z]);
            if (listed is not null) foreach (var index in listed) indices.Add(first + (int)index);
            else for (var i = 0; i < points.Length; i++) indices.Add(first + i);
        }
        return indices.Count == 0 ? null : new([.. vertices], [.. indices]);
    }
}
