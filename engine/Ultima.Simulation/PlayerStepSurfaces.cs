namespace Ultima.Terrain;

/// <summary>
/// Low obstacles the feet can stand on, kept as world-space triangles. Units are metres.
/// Input per obstacle: [min x, max x, min z, max z, min y, max y, triangle count], then nine
/// coordinates per triangle. The renderer uploads enabled obstacles whenever they change.
/// </summary>
internal sealed partial class PlayerStepSurfaces
{
    // Obstacles taller than this cannot be stepped on and are not stored.
    internal const double MaximumHeight = 1;
    // Shoe footprint in metres at the 1.75 m reference body: half length ahead, heel ratio, half width.
    private const double ToeReach = .19, HeelRatio = .84, HalfWidth = .060, ReferenceHeight = 1.75;
    private Obstacle[] _obstacles = [];

    internal void Set(ReadOnlySpan<double> values)
    {
        var obstacles = new List<Obstacle>();
        var i = 0;
        while (i + 7 <= values.Length)
        {
            var count = (int)values[i + 6];
            var length = count * 9;
            if (count < 0 || i + 7 + length > values.Length) break;
            var triangles = new float[length];
            for (var t = 0; t < length; t++) triangles[t] = (float)values[i + 7 + t];
            obstacles.Add(new(values[i], values[i + 1], values[i + 2], values[i + 3], values[i + 4], values[i + 5], triangles));
            i += 7 + length;
        }
        _obstacles = [.. obstacles];
    }

    /// <summary>
    /// Highest support under a sole at (x, z), at least <paramref name="ground"/>. With a finite
    /// <paramref name="yaw"/> the query covers the shoe footprint, so a toe or heel reaches a ledge
    /// before the sole centre crosses its edge. <paramref name="reach"/> is the downward ray length.
    /// </summary>
    internal double At(double x, double z, double ground, double yaw, double bodyHeight, double reach,
        Func<double, double, double, bool> canStep)
    {
        var top = ground;
        var scale = bodyHeight / ReferenceHeight;
        var length = double.IsFinite(yaw) ? ToeReach * scale : 0;
        var (sin, cos) = Math.SinCos(double.IsFinite(yaw) ? yaw : 0);
        foreach (var obstacle in _obstacles)
        {
            if (x < obstacle.MinX - length || x > obstacle.MaxX + length || z < obstacle.MinZ - length || z > obstacle.MaxZ + length) continue;
            if (!canStep(obstacle.MinY, obstacle.MaxY, ground)) continue;
            for (var i = 0; i < (length > 0 ? 9 : 1); i++)
            {
                var along = i % 3 == 1 ? length : i % 3 == 2 ? -length * HeelRatio : 0;
                var across = i / 3 == 1 ? HalfWidth * scale : i > 5 ? -HalfWidth * scale : 0;
                var px = x + along * sin + across * cos;
                var pz = z + along * cos - across * sin;
                if (px < obstacle.MinX || px > obstacle.MaxX || pz < obstacle.MinZ || pz > obstacle.MaxZ) continue;
                if (Highest(obstacle.Triangles, px, pz, ground + reach, ground) is { } hit) top = Math.Max(top, hit);
                if (top >= obstacle.MaxY - 1e-5) break;
            }
        }
        return top;
    }

    // Highest triangle point on the vertical line (x, z) between the two heights, or null.
    private static double? Highest(float[] triangles, double x, double z, double from, double to)
    {
        double? best = null;
        for (var t = 0; t + 8 < triangles.Length; t += 9)
        {
            double ax = triangles[t], ay = triangles[t + 1], az = triangles[t + 2];
            double bx = triangles[t + 3], by = triangles[t + 4], bz = triangles[t + 5];
            double cx = triangles[t + 6], cy = triangles[t + 7], cz = triangles[t + 8];
            var det = (bz - cz) * (ax - cx) + (cx - bx) * (az - cz);
            if (Math.Abs(det) < 1e-12) continue;
            var u = ((bz - cz) * (x - cx) + (cx - bx) * (z - cz)) / det;
            var v = ((cz - az) * (x - cx) + (ax - cx) * (z - cz)) / det;
            var w = 1 - u - v;
            if (u < -1e-9 || v < -1e-9 || w < -1e-9) continue;
            var y = u * ay + v * by + w * cy;
            if (y > from || y < to) continue;
            if (best is not { } current || y > current) best = y;
        }
        return best;
    }
}
