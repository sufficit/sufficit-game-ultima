using System.Numerics;

namespace Ultima.Tools;

internal static partial class GarmentFit
{
    /// <summary>
    /// Moves every point that is under a mesh's surface, or closer to it than the clearance, out to the
    /// clearance along the surface normal, and returns how many moved. A part fitted to a slightly
    /// different head would otherwise sink into this one.
    /// </summary>
    internal static int PushOutside(Glb glb, string name, Vector3[] points, float clearance)
    {
        var surface = Load(glb, name);
        var moved = 0;
        for (var p = 0; p < points.Length; p++)
        {
            var best = default(Vector3);
            var normal = Vector3.UnitY;
            var bestSquared = float.PositiveInfinity;
            for (var i = 0; i < surface.Triangles.Length; i += 3)
            {
                Vector3 a = surface.Points[surface.Triangles[i]], b = surface.Points[surface.Triangles[i + 1]], c = surface.Points[surface.Triangles[i + 2]];
                var candidate = ClosestOnTriangle(points[p], a, b, c);
                var squared = Vector3.DistanceSquared(points[p], candidate);
                if (squared >= bestSquared) continue;
                (best, bestSquared, normal) = (candidate, squared, Vector3.Cross(b - a, c - a));
            }
            if (normal.LengthSquared() == 0) continue;
            normal = Vector3.Normalize(normal);
            if (Vector3.Dot(points[p] - best, normal) >= clearance) continue;
            points[p] = best + normal * clearance;
            moved++;
        }
        return moved;
    }
}
