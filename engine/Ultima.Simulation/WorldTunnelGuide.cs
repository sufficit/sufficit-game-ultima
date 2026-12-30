using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The line that shows the tunnel points chosen so far: just above the ground, or a short post while there is a
/// single point. Any view can draw the segments.
/// </summary>
internal static class WorldTunnelGuide
{
    internal const double Lift = .2, Post = .35, Shortest = .001;

    /// <summary>How thick the line is, from its middle, and how many flat sides it has.</summary>
    internal const float Radius = .03f;

    /// <inheritdoc cref="Radius"/>
    internal const int Sides = 6;

    /// <summary>The amber the line shines with, whatever the light around it.</summary>
    internal static Vector3 Glow { get; } = new(1, .8f, .33f);

    /// <summary>A place in the world, with Y up.</summary>
    internal readonly record struct Point(double X, double Y, double Z);

    /// <summary>One straight piece of the line.</summary>
    internal readonly record struct Segment(Point From, Point To);

    /// <summary>The pieces to draw for the chosen ground points, in order; repeated points add none.</summary>
    internal static List<Segment> Segments(IReadOnlyList<Point> points)
    {
        var segments = new List<Segment>();
        if (points.Count == 0) return segments;
        var start = Raised(points[0]);
        if (points.Count == 1)
        {
            segments.Add(new(start, start with { Y = start.Y + Post }));
            return segments;
        }
        for (var i = 1; i < points.Count; i++)
        {
            var to = Raised(points[i]);
            double x = to.X - start.X, y = to.Y - start.Y, z = to.Z - start.Z;
            if (Math.Sqrt(x * x + y * y + z * z) >= Shortest) segments.Add(new(start, to));
            start = to;
        }
        return segments;
    }

    private static Point Raised(Point point) => point with { Y = point.Y + Lift };
}
