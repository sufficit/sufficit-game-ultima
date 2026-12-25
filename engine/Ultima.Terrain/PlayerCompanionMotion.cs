namespace Ultima.Terrain;

internal static class PlayerCompanionMotion
{
    internal readonly record struct Frame(double X, double Z, double Yaw, double Phase, double Distance);

    /// <summary>Radius of the patrol circle around the home, in metres.</summary>
    internal const double PatrolRadius = 1.4;

    internal static Frame Patrol(double x, double z, double yaw, double homeX, double homeZ, double phase, double delta)
    {
        phase = (phase + delta * 0.65) % Math.Tau;
        var (sin, cos) = Math.SinCos(phase);
        var nextX = homeX + sin * PatrolRadius;
        var nextZ = homeZ + cos * PatrolRadius;
        var nextYaw = Turn(yaw, phase + Math.PI / 2, 1 - Math.Exp(-7 * delta));
        return new(nextX, nextZ, nextYaw, phase, Distance(nextX - x, nextZ - z));
    }

    internal static Frame Follow(double x, double z, double yaw, double targetX, double targetZ, double targetYaw,
        double delta)
    {
        if (x == targetX && z == targetZ && yaw == targetYaw) return new(x, z, yaw, 0, 0);
        var blend = 1 - Math.Exp(-12 * delta);
        var nextX = x + (targetX - x) * blend;
        var nextZ = z + (targetZ - z) * blend;
        if ((targetX - nextX) * (targetX - nextX) + (targetZ - nextZ) * (targetZ - nextZ) < 1e-8)
            (nextX, nextZ) = (targetX, targetZ);

        var nextYaw = Turn(yaw, targetYaw, blend);
        if (Math.Abs(nextYaw - targetYaw) < 1e-5 || Math.Abs(Math.Abs(nextYaw - targetYaw) - Math.Tau) < 1e-5)
            nextYaw = targetYaw;
        return new(nextX, nextZ, nextYaw, 0, Distance(nextX - x, nextZ - z));
    }

    private static double Turn(double yaw, double target, double blend)
    {
        var difference = target - yaw;
        if (Math.Abs(difference) > Math.PI)
            difference = Math.Atan2(Math.Sin(difference), Math.Cos(difference));
        return yaw + difference * blend;
    }

    private static double Distance(double x, double z) => Math.Sqrt(x * x + z * z);
}
