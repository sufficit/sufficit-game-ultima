using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>The shared acetate frame and clear lenses in Innerscene bind-pose metres, with +Z toward the face front.</summary>
internal static class GraphicsCastEyewear
{
    private const float EyeY = 1.574f;
    private const int TubeSides = 8;
    private static readonly Lazy<Mesh> Shared = new(Build);
    internal static Mesh Mesh => Shared.Value;

    private static Mesh Build()
    {
        var frame = new Material { Name = "cast-acetate", BaseColorFactor = new(.067f, .054f, .048f, 1),
            RoughnessFactor = .26f, MetallicFactor = 0 };
        var glass = new Material { Name = "cast-lens", BaseColorFactor = new(.7f, .86f, .94f, .16f),
            RoughnessFactor = .09f, MetallicFactor = 0, AlphaMode = AlphaMode.Blend, DoubleSided = true };
        var mesh = new Mesh { Name = "cast-eyewear" };
        var positions = new List<Vector3>();
        var triangles = new List<uint>();
        foreach (var side in new[] { -1, 1 })
        {
            var center = side * .035f;
            var rim = Rim(center);
            Tube(rim, .0021f, closed: true, positions, triangles);
            var hinge = Face(side * .063f, EyeY + .007f);
            Vector3[] temple = [hinge, new(side * .067f, EyeY + .007f, .156f), new(side * .072f, 1.575f, .118f),
                new(side * .077f, 1.566f, .069f), new(side * .079f, 1.562f, .045f),
                new(side * .080f, 1.558f, .030f), new(side * .080f, 1.548f, .020f), new(side * .079f, 1.534f, .014f)];
            Tube(temple, .0018f, closed: false, positions, triangles);
            mesh.Primitives.Add(Lens(rim, center, glass));
        }
        Vector3[] bridge = [Face(-.008f, EyeY + .004f), Face(-.004f, EyeY + .008f),
            Face(0, EyeY + .009f), Face(.004f, EyeY + .008f), Face(.008f, EyeY + .004f)];
        Tube(bridge, .0018f, closed: false, positions, triangles);
        mesh.Primitives.Add(Primitive(positions, triangles, frame));
        return mesh;
    }

    private static Vector3 Face(float x, float y)
    {
        var t = x / .063f;
        return new(x, y, .169f - .0035f * t * t + .075f * (y - EyeY));
    }

    private static Vector3[] Rim(float center)
    {
        const int samples = 6;
        const float radius = .0095f;
        var ring = new Vector3[4 * (samples + 1)];
        for (var corner = 0; corner < 4; corner++)
        {
            var middle = (corner + .5f) * MathF.PI / 2;
            var x = center + Math.Sign(MathF.Cos(middle)) * (.028f - radius);
            var y = EyeY + Math.Sign(MathF.Sin(middle)) * (.0175f - radius);
            for (var i = 0; i <= samples; i++)
            {
                var (sin, cos) = MathF.SinCos((corner + i / (float)samples) * MathF.PI / 2);
                ring[corner * (samples + 1) + i] = Face(x + cos * radius, y + sin * radius);
            }
        }
        return ring;
    }

    private static MeshPrimitive Lens(Vector3[] rim, float x, Material material)
    {
        var center = Face(x, EyeY);
        Vector3 Dome(Vector3 p, float bulge) => p with { Z = p.Z + bulge };
        var positions = new List<Vector3> { Dome(center, .004f) };
        positions.AddRange(rim.Select(p => Dome(Vector3.Lerp(center, p, .54f), .003f)));
        positions.AddRange(rim);
        var triangles = new List<uint>();
        var count = (uint)rim.Length;
        for (uint i = 0; i < count; i++)
        {
            var j = (i + 1) % count;
            triangles.AddRange([0, i + 1, j + 1, i + 1, i + 1 + count, j + 1, j + 1, i + 1 + count, j + 1 + count]);
        }
        return Primitive(positions, triangles, material);
    }

    private static void Tube(Vector3[] path, float radius, bool closed, List<Vector3> points, List<uint> triangles)
    {
        var start = (uint)points.Count;
        var n = path.Length;
        for (var i = 0; i < n; i++)
        {
            var before = closed ? (i + n - 1) % n : Math.Max(0, i - 1);
            var after = closed ? (i + 1) % n : Math.Min(n - 1, i + 1);
            var forward = Vector3.Normalize(path[after] - path[before]);
            var side = Vector3.Normalize(Vector3.Cross(forward, closed ? Vector3.UnitZ : Vector3.UnitY));
            var up = Vector3.Cross(forward, side);
            for (uint j = 0; j < TubeSides; j++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * j / TubeSides);
                points.Add(path[i] + radius * (side * cos + up * sin));
                if (!closed && i == n - 1) continue;
                var a = start + (uint)i * TubeSides + j;
                var b = start + (uint)((i + 1) % n) * TubeSides + j;
                var delta = j == TubeSides - 1 ? -(TubeSides - 1) : 1;
                var c = (uint)(a + delta);
                var d = (uint)(b + delta);
                triangles.AddRange([a, c, b, b, c, d]);
            }
        }
    }

    private static MeshPrimitive Primitive(List<Vector3> points, List<uint> triangles, Material material)
    {
        var primitive = new MeshPrimitive { Positions = points.ToArray(), Indices = triangles.ToArray(), Material = material };
        primitive.ComputeNormals();
        return primitive;
    }
}
