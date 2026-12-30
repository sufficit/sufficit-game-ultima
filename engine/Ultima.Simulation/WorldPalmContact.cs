using System.Numerics;

namespace Ultima.Terrain;

internal static class WorldPalmContact
{
    // Query and vertices share the mesh's scaled local frame, in metres.
    internal static Vector3 Anchor(Vector3 query, ReadOnlySpan<double> vertices, ReadOnlySpan<int> indices, Vector3 scale)
    {
        Vector3 nearest = new(float.NaN);
        var distance = float.PositiveInfinity;
        for (var i = 0; i + 2 < indices.Length; i += 3)
        {
            var a = Vertex(vertices, indices[i]) * scale;
            var b = Vertex(vertices, indices[i + 1]) * scale;
            var c = Vertex(vertices, indices[i + 2]) * scale;
            var normal = Vector3.Cross(b - a, c - a);
            var area = normal.LengthSquared();
            if (area < 1e-16f) continue;
            var point = query - normal * (Vector3.Dot(query - a, normal) / area);
            if (Vector3.Dot(Vector3.Cross(b - a, point - a), normal) >= 0 &&
                Vector3.Dot(Vector3.Cross(c - b, point - b), normal) >= 0 &&
                Vector3.Dot(Vector3.Cross(a - c, point - c), normal) >= 0) Consider(point);
            else
            {
                Consider(Edge(a, b, query));
                Consider(Edge(b, c, query));
                Consider(Edge(c, a, query));
            }
        }
        return nearest / scale;

        void Consider(Vector3 point)
        {
            var candidate = Vector3.DistanceSquared(point, query);
            if (candidate < distance) (nearest, distance) = (point, candidate);
        }
    }

    private static Vector3 Vertex(ReadOnlySpan<double> data, int index) =>
        new((float)data[index * 3], (float)data[index * 3 + 1], (float)data[index * 3 + 2]);

    private static Vector3 Edge(Vector3 a, Vector3 b, Vector3 point)
    {
        var edge = b - a;
        return a + edge * Math.Clamp(Vector3.Dot(point - a, edge) / edge.LengthSquared(), 0, 1);
    }

    private static readonly (float Sin, float Cos)[] Bends = Enumerable.Range(0, 25)
        .Select(i => MathF.SinCos(i * .045f)).ToArray();

    // Find the smallest forward bend that puts both anchors inside the measured arm spans.
    internal static float Brace(ReadOnlySpan<double> arms, Vector3 pivot, float yaw)
    {
        var axis = new Vector3(MathF.Cos(yaw), 0, -MathF.Sin(yaw));
        Span<Vector3> shoulders = stackalloc Vector3[2], goals = stackalloc Vector3[2];
        Span<float> spans = stackalloc float[2];
        Span<Vector3> radial = stackalloc Vector3[2], tangents = stackalloc Vector3[2], centers = stackalloc Vector3[2];
        for (var side = 0; side < 2; side++)
        {
            var data = arms[(side * 15)..];
            shoulders[side] = Vertex(data, 0);
            var elbow = Vertex(data, 1);
            spans[side] = Vector3.Distance(shoulders[side], elbow) + Vector3.Distance(elbow, Vertex(data, 2)) - .012f;
            goals[side] = Vertex(data, 3);
            var offset = shoulders[side] - pivot;
            var parallel = axis * Vector3.Dot(axis, offset);
            centers[side] = pivot + parallel;
            radial[side] = offset - parallel;
            tangents[side] = Vector3.Cross(axis, offset);
        }
        var best = float.PositiveInfinity;
        var angle = 0f;
        var previousGap = 0f;
        for (var i = 0; i <= 24; i++)
        {
            var test = i * .045f;
            var (sin, cos) = Bends[i];
            var gap = float.NegativeInfinity;
            for (var side = 0; side < 2; side++)
            {
                var shoulder = centers[side] + radial[side] * cos + tangents[side] * sin;
                gap = Math.Max(gap, Vector3.Distance(shoulder, goals[side]) - spans[side]);
            }
            if (gap < best) (best, angle) = (gap, test);
            if (gap <= 0)
                return i == 0 ? 0 : test - .045f * (-gap / (previousGap - gap));
            previousGap = gap;
        }
        return angle;
    }

    /// <summary>Where an elbow points while the palms rest on a load: down and outwards. Side 0 is the left arm.</summary>
    internal static (double X, double Y, double Z) ElbowPole(int side, double yaw)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var sign = side == 0 ? -1 : 1;
        return (sign * cos, -.2, -sign * sin);
    }

    /// <summary>The direction an upright back takes after leaning forward by the bend of <see cref="Brace"/>.</summary>
    internal static Vector3 LeanAxis(float bend, double yaw)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var (lean, rise) = Math.SinCos(bend);
        return new((float)(sin * lean), (float)rise, (float)(cos * lean));
    }

    internal static double ErrorCm(double x, double y, double z) => 100 * double.Hypot(double.Hypot(x, z), y);
}
