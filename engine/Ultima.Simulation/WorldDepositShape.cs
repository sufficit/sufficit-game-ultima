using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How the water and the deposits a dig exposes look, by the kind their record carries. It uses no renderer type.</summary>
internal static class WorldDepositShape
{
    /// <summary>The kinds of record: level groundwater, then stone, iron and copper.</summary>
    internal const int Water = 0, Stone = 1, Iron = 2, Copper = 3, Kinds = 4;

    /// <summary>The red, green, blue and opacity of a kind, from 0 to 1. Only the water lets light through.</summary>
    internal static Vector4 Color(int kind) => kind switch
    {
        Water => new(.11f, .32f, .33f, .65f),
        Stone => new(.45f, .41f, .34f, 1),
        Iron => new(.40f, .22f, .13f, 1),
        Copper => new(.52f, .31f, .18f, 1),
        _ => throw new ArgumentOutOfRangeException(nameof(kind)),
    };

    /// <summary>How rough a kind is, from 0 to 1: the water shines, the deposits do not.</summary>
    internal static float Roughness(int kind) => kind == Water ? .16f : .83f;

    /// <summary>
    /// A deposit is an eight-sided lump around its centre: its long and short half axes on the ground, and how far it
    /// rises above and sinks below. The place turns it, so that neighbours do not line up.
    /// </summary>
    internal static (Vector3 Side, Vector3 Front, float Rise, float Sink) Lump(float turn, float radius)
    {
        var side = new Vector3(MathF.Cos(turn), 0, MathF.Sin(turn)) * radius * 1.3f;
        return (side, new Vector3(-side.Z, 0, side.X) * .72f, radius * .74f, radius * .6f);
    }

    /// <summary>
    /// The triangles of every record of one kind, in engine axes: three points each, with one normal per point. The water
    /// is a level sheet and a deposit is a lump. The points are listed as the renderer expects them after it mirrors Z.
    /// </summary>
    internal static (Vector3[] Points, Vector3[] Normals) Triangles(double[] records, int kind)
    {
        List<Vector3> points = [], normals = [];
        for (var i = 0; i < records.Length; i += 6)
        {
            if (records[i] != kind) continue;
            var center = new Vector3((float)records[i + 1], (float)records[i + 2], (float)records[i + 3]);
            var radius = (float)records[i + 4];
            if (kind == Water)
            {
                var right = Vector3.UnitX * (radius / 2);
                var back = Vector3.UnitZ * (-(float)records[i + 5] / 2);
                Add(center - right - back, center - right + back, center + right + back);
                Add(center - right - back, center + right + back, center + right - back);
                continue;
            }
            var (side, front, rise, sink) = Lump(center.X + center.Z, radius);
            // The lump is given with Z mirrored.
            side.Z = -side.Z;
            front.Z = -front.Z;
            var top = center + Vector3.UnitY * rise;
            var bottom = center - Vector3.UnitY * sink;
            Face(side, front);
            Face(front, -side);
            Face(-side, -front);
            Face(-front, side);

            void Face(Vector3 a, Vector3 b)
            {
                Add(center + b, center + a, top);
                Add(center + a, center + b, bottom);
            }
        }
        return ([.. points], [.. normals]);

        void Add(Vector3 a, Vector3 b, Vector3 c)
        {
            var normal = Vector3.Normalize(Vector3.Cross(c - a, b - a));
            points.AddRange([a, b, c]);
            normals.AddRange([normal, normal, normal]);
        }
    }
}
