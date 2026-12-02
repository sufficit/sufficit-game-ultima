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

    internal static double GripInput(double backwardX, double backwardZ, double forwardX, double forwardZ,
        double inputX, double inputZ) => Math.Clamp(
            (backwardX * forwardX + backwardZ * forwardZ) * inputZ +
            (backwardX * forwardZ - backwardZ * forwardX) * inputX, -1, 1);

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
        return ClearTurn(x, z, yaw, nextX, nextZ, yaw, bottom, top, halfX, halfZ, obstacles);
    }

    // Test the four separating axes of the oriented load and each world-space obstacle.
    private static double Penetration(double x, double z, double yaw, double hx, double hz, ReadOnlySpan<double> box)
    {
        var (s, c) = Math.SinCos(yaw);
        var bx = (box[1] - box[0]) * .5;
        var bz = (box[3] - box[2]) * .5;
        x -= box[0] + bx;
        z -= box[2] + bz;
        var ac = Math.Abs(c);
        var absSin = Math.Abs(s);
        return Math.Min(Math.Min(hx * ac + hz * absSin + bx - Math.Abs(x), hx * absSin + hz * ac + bz - Math.Abs(z)),
            Math.Min(hx + bx * ac + bz * absSin - Math.Abs(x * c - z * s),
                hz + bx * absSin + bz * ac - Math.Abs(x * s + z * c)));
    }

    internal static bool ClearTurn(double x, double z, double yaw, double nx, double nz, double nextYaw,
        double bottom, double top, double hx, double hz, ReadOnlySpan<double> obstacles)
    {
        for (var i = 0; i + WorldCarry.ObstacleStride <= obstacles.Length; i += WorldCarry.ObstacleStride)
        {
            var box = obstacles[i..];
            if (top <= box[4] || bottom + .035 >= box[5]) continue;
            var after = Penetration(nx, nz, nextYaw, hx, hz, box);
            if (after > 1e-8 && after >= Penetration(x, z, yaw, hx, hz, box) - 1e-8) return false;
        }
        return true;
    }

    // Rotate about the moving grip. The player and grip keep their relative pose.
    internal static bool TryPivot(double x, double z, double yaw, double playerX, double playerZ,
        double dx, double dz, double bottom, double top, double hx, double hz, ReadOnlySpan<double> obstacles,
        out double nx, out double nz, out double turn)
    {
        var step = double.Hypot(dx, dz);
        var radians = Math.Min(.08, 2 * step / Math.Max(.15, Math.Max(hx, hz)));
        for (var sign = -1; sign <= 1; sign += 2)
        {
            turn = sign * radians;
            var clear = true;
            nx = x;
            nz = z;
            for (var sample = 1; sample <= 4; sample++)
            {
                var t = sample * .25;
                var (s, c) = Math.SinCos(turn * t);
                nx = x + dx * t + (x - playerX) * (c - 1) + (z - playerZ) * s;
                nz = z + dz * t + (z - playerZ) * (c - 1) - (x - playerX) * s;
                if (ClearTurn(x, z, yaw, nx, nz, yaw + turn * t, bottom, top, hx, hz, obstacles)) continue;
                clear = false;
                break;
            }
            if (clear) return true;
        }
        (nx, nz, turn) = (x, z, 0);
        return false;
    }
}
