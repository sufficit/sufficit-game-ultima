namespace Ultima.Terrain;

// Transform of a planted object from its server parameters (moved from game-placements.js): per-axis scales within
// 0.05 to 8 around the uniform scale, a height in metres (0.1 to 56) that overrides the vertical scale, a tint and a
// yaw within one turn either way. Absent or non-finite parameters are NaN.
internal static class WorldPlacementTransform
{
    internal const int White = 0xffffff;

    /// <summary>Returns [scale x, scale y, scale z, yaw, tint].</summary>
    internal static double[] Resolve(double scale, double rotation, double scaleX, double scaleY, double scaleZ, double heightM,
        double tintRgb, double rotationY, double baseHeight)
    {
        var uniform = double.IsFinite(scale) && scale != 0 ? scale : 1;
        var sx = Read(scaleX, uniform, .05, 8);
        var sy = Read(scaleY, uniform, .05, 8);
        var sz = Read(scaleZ, uniform, .05, 8);
        if (double.IsFinite(heightM) && baseHeight > 0) sy = Math.Clamp(heightM, .1, 56) / baseHeight;
        var yaw = Read(rotationY, double.IsFinite(rotation) ? rotation : 0, -2 * Math.PI, 2 * Math.PI);
        return [sx, sy, sz, yaw, Read(tintRgb, White, 0, White)];
    }

    private static double Read(double value, double fallback, double min, double max) =>
        double.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
}
