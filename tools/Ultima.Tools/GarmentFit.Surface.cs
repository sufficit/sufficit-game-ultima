using System.Numerics;

namespace Ultima.Tools;

internal static partial class GarmentFit
{
    private static float Distance(Surface surface, Vector3 point) => Vector3.Distance(point, Closest(surface, point));

    private static Vector3 Closest(Surface surface, Vector3 point)
    {
        var best = default(Vector3);
        var bestSquared = float.PositiveInfinity;
        for (var i = 0; i < surface.Triangles.Length; i += 3)
        {
            var candidate = ClosestOnTriangle(point, surface.Points[surface.Triangles[i]],
                surface.Points[surface.Triangles[i + 1]], surface.Points[surface.Triangles[i + 2]]);
            var squared = Vector3.DistanceSquared(point, candidate);
            if (squared < bestSquared) (best, bestSquared) = (candidate, squared);
        }
        return best;
    }

    // Closest point on a triangle by its Voronoi regions (Ericson, Real-Time Collision Detection).
    private static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 ab = b - a, ac = c - a, ap = p - a;
        float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
        if (d1 <= 0 && d2 <= 0) return a;
        var bp = p - b;
        float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
        if (d3 >= 0 && d4 <= d3) return b;
        var vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0) return a + ab * (d1 / (d1 - d3));
        var cp = p - c;
        float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
        if (d6 >= 0 && d5 <= d6) return c;
        var vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0) return a + ac * (d2 / (d2 - d6));
        var va = d3 * d6 - d5 * d4;
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) return b + (c - b) * ((d4 - d3) / (d4 - d3 + d5 - d6));
        var denominator = 1 / (va + vb + vc);
        return a + ab * (vb * denominator) + ac * (vc * denominator);
    }

    // Distance along a ray to the first triangle it crosses, or null beyond the limit (Möller-Trumbore).
    private static double? RayDistance(Surface surface, Vector3 origin, Vector3 direction, float limit)
    {
        double? nearest = null;
        for (var i = 0; i < surface.Triangles.Length; i += 3)
        {
            var a = surface.Points[surface.Triangles[i]];
            Vector3 edge1 = surface.Points[surface.Triangles[i + 1]] - a, edge2 = surface.Points[surface.Triangles[i + 2]] - a;
            var h = Vector3.Cross(direction, edge2);
            var determinant = Vector3.Dot(edge1, h);
            if (Math.Abs(determinant) < 1e-9f) continue;
            var s = origin - a;
            var u = Vector3.Dot(s, h) / determinant;
            if (u is < 0 or > 1) continue;
            var q = Vector3.Cross(s, edge1);
            var v = Vector3.Dot(direction, q) / determinant;
            if (v < 0 || u + v > 1) continue;
            var distance = Vector3.Dot(edge2, q) / determinant;
            if (distance > 1e-6f && distance <= limit && (nearest is null || distance < nearest)) nearest = distance;
        }
        return nearest;
    }

    // Area-weighted normals shared by vertices at the same place, so seams stay smooth.
    private static Vector3[] Normals(Surface surface)
    {
        static (int, int, int) Key(Vector3 point) =>
            ((int)MathF.Round(point.X * 1e5f), (int)MathF.Round(point.Y * 1e5f), (int)MathF.Round(point.Z * 1e5f));
        var sums = new Dictionary<(int, int, int), Vector3>();
        for (var i = 0; i < surface.Triangles.Length; i += 3)
        {
            Vector3 a = surface.Points[surface.Triangles[i]], b = surface.Points[surface.Triangles[i + 1]], c = surface.Points[surface.Triangles[i + 2]];
            var normal = Vector3.Cross(b - a, c - a);
            foreach (var corner in (ReadOnlySpan<Vector3>)[a, b, c])
                sums[Key(corner)] = sums.GetValueOrDefault(Key(corner)) + normal;
        }
        return surface.Points.Select(point => sums.TryGetValue(Key(point), out var sum) && sum.LengthSquared() > 0
            ? Vector3.Normalize(sum) : Vector3.UnitY).ToArray();
    }
}
