namespace Ultima.Terrain;

/// <summary>Ground drag limits in metres, seconds, kilograms and newtons.</summary>
internal static class WorldDrag
{
    internal const double SlopeProbe = .30;
    private const double Reach = .82;

    internal static bool CanGrip(double mass, double capacity) =>
        double.IsFinite(mass) && double.IsFinite(capacity) && mass > 0 && mass <= 3 * capacity;

    internal static bool InReach(double dx, double dz, double yaw, double halfX, double halfZ)
    {
        var (sin, cos) = Math.SinCos(yaw);
        return double.Hypot(Math.Max(0, Math.Abs(dx * cos - dz * sin) - halfX),
            Math.Max(0, Math.Abs(dx * sin + dz * cos) - halfZ)) <= Reach;
    }

    internal static double PullInput(double backwardX, double backwardZ, double forwardX, double forwardZ,
        double inputX, double inputZ) => Math.Clamp(
            (backwardX * forwardX + backwardZ * forwardZ) * inputZ +
            (backwardX * forwardZ - backwardZ * forwardX) * inputX, 0, 1);

    // TerrainPalette order: grass, dirt, sand, stone, snow and water.
    internal static double Friction(int material) => material switch
    {
        1 => .42, 2 => .67, 3 => .36, 4 => .48, 5 => double.PositiveInfinity, _ => .56
    };

    /// <summary>Pulling speed from the force left after friction and the weight component along the slope.</summary>
    internal static double Speed(double mass, double capacity, double friction, double grade)
    {
        if (!CanGrip(mass, capacity) || !double.IsFinite(friction) || !double.IsFinite(grade) || Math.Abs(grade) > .55) return 0;
        var pull = WorldAssetPhysics.Weight(capacity) * 1.25;
        var resistance = WorldAssetPhysics.Weight(mass) * Math.Max(.2, friction + grade) / Math.Sqrt(1 + grade * grade);
        return 1.10 * Math.Clamp(1 - resistance / pull, 0, 1);
    }

    internal static double Support(double x, double z, double yaw, double halfX, double halfZ, Func<double, double, double> floor)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var highest = floor(x, z);
        for (var side = -1; side <= 1; side += 2)
        for (var end = -1; end <= 1; end += 2)
            highest = Math.Max(highest, floor(x + side * halfX * cos + end * halfZ * sin,
                z - side * halfX * sin + end * halfZ * cos));
        return highest;
    }

    internal static bool Clear(double x, double z, double nextX, double nextZ, double bottom, double top,
        double yaw, double halfX, double halfZ, ReadOnlySpan<double> obstacles)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var hx = halfX * Math.Abs(cos) + halfZ * Math.Abs(sin);
        var hz = halfX * Math.Abs(sin) + halfZ * Math.Abs(cos);
        for (var i = 0; i + WorldCarry.ObstacleStride <= obstacles.Length; i += WorldCarry.ObstacleStride)
        {
            if (top <= obstacles[i + 4] || bottom + .035 >= obstacles[i + 5]) continue;
            var after = Overlap(nextX, hx, obstacles[i], obstacles[i + 1]) *
                Overlap(nextZ, hz, obstacles[i + 2], obstacles[i + 3]);
            if (after <= 0) continue;
            var before = Overlap(x, hx, obstacles[i], obstacles[i + 1]) * Overlap(z, hz, obstacles[i + 2], obstacles[i + 3]);
            if (after >= before - 1e-7) return false;
        }
        return true;
    }

    private static double Overlap(double center, double half, double min, double max) =>
        Math.Max(0, Math.Min(center + half, max) - Math.Max(center - half, min));
}
