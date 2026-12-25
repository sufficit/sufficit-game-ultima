namespace Ultima.Terrain;

/// <summary>Approximate painted-water current in east and north metres per second.</summary>
internal static class WorldWaterFlow
{
    internal static (double East, double North) At(TerrainSurface surface, double x, double z, double radius)
    {
        // Sample across the brush instead of letting small terrain ripples dictate its current.
        var step = Math.Clamp(radius * .5, .35, 1.5);
        var east = (surface.Height(x - step, z) - surface.Height(x + step, z)) / (2 * step);
        var north = (surface.Height(x, z - step) - surface.Height(x, z + step)) / (2 * step);
        var slope = double.Hypot(east, north);
        if (slope <= .025) return (0, 0);
        var speed = Math.Min(1.6, (slope - .025) * 2.3);
        return (east * speed / slope, north * speed / slope);
    }
}
