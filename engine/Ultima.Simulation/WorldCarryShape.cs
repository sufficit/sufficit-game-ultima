using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Local bounds of a model and its widest horizontal reach where the hands close.</summary>
internal sealed record WorldCarryShape(Vector3 Min, Vector3 Max, double Reach)
{
    /// <summary>Measures the points of every part of a model, or returns null without any point.</summary>
    internal static WorldCarryShape? Measure(IEnumerable<IEnumerable<Vector3>> parts)
    {
        var points = parts.SelectMany(part => part).ToArray();
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (var point in points) (min, max) = (Vector3.Min(min, point), Vector3.Max(max, point));
        if (!(max.X >= min.X)) return null;
        double from = min.Y + .18 * (max.Y - min.Y), to = min.Y + .38 * (max.Y - min.Y), reach = 0;
        foreach (var point in points)
            if (point.Y >= from && point.Y <= to) reach = Math.Max(reach, double.Hypot(point.X, point.Z));
        return new(min, max, reach);
    }
}
