namespace Ultima.Terrain;

// Rules for the pose the browser keeps between visits: world bounds, room inset, rounding and write throttle.
internal static class PlayerPoseRecord
{
    internal const double WorldLimit = 400;
    internal const double RoomInset = .25;
    internal const double WriteIntervalMs = 1000;

    // A stored pose stays within the world and carries at most one full turn of yaw.
    internal static bool Valid(double x, double z, double yaw) =>
        double.IsFinite(x) && Math.Abs(x) <= WorldLimit &&
        double.IsFinite(z) && Math.Abs(z) <= WorldLimit &&
        double.IsFinite(yaw) && Math.Abs(yaw) <= 2 * Math.PI;

    // A saved pose is restored when valid and, in a room (walk bounds not NaN), strictly inside the inset walls.
    internal static bool Restorable(double x, double z, double yaw, double minX, double maxX, double minZ, double maxZ) =>
        Valid(x, z, yaw) && (double.IsNaN(minX) ||
            x > minX + RoomInset && x < maxX - RoomInset && z > minZ + RoomInset && z < maxZ - RoomInset);

    // Millimetre position and 1e-4 radian yaw wrapped into [-π, π], so small jitter does not rewrite the record.
    // Writes NaN into the result when the rounded pose is not valid.
    internal static void Quantize(double x, double z, double yaw, Span<double> result)
    {
        var angle = Math.Abs(yaw) > Math.PI + .00005 ? Math.Atan2(Math.Sin(yaw), Math.Cos(yaw)) : yaw;
        result[0] = Round(x, 1000);
        result[1] = Round(z, 1000);
        result[2] = Round(angle, 10000);
        if (!Valid(result[0], result[1], result[2])) result[0] = result[1] = result[2] = double.NaN;
    }

    // Same result as JavaScript Math.round(value * scale) / scale.
    private static double Round(double value, double scale) => Math.Floor(value * scale + .5) / scale;
}
