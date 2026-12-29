using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

// Shapes the library's MeshBuilder lacks, built like the Babylon.js MeshBuilder ones the game used: a capped cylinder
// or frustum along Y, centred on the origin, with flat side faces for low tessellations.
internal static class GraphicsShapes
{
    internal static MeshPrimitive Cylinder(float height, float bottomRadius, float topRadius, int sides, Material material)
    {
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var indices = new List<uint>();
        float half = height / 2;
        for (var i = 0; i < sides; i++)
        {
            float a0 = MathF.Tau * i / sides, a1 = MathF.Tau * (i + 1) / sides;
            Vector3 b0 = new(MathF.Cos(a0) * bottomRadius, -half, MathF.Sin(a0) * bottomRadius);
            Vector3 b1 = new(MathF.Cos(a1) * bottomRadius, -half, MathF.Sin(a1) * bottomRadius);
            Vector3 t0 = new(MathF.Cos(a0) * topRadius, half, MathF.Sin(a0) * topRadius);
            Vector3 t1 = new(MathF.Cos(a1) * topRadius, half, MathF.Sin(a1) * topRadius);
            var normal = Vector3.Normalize(Vector3.Cross(t0 - b0, b1 - b0));
            Quad(positions, normals, indices, b0, b1, t1, t0, normal);
            Triangle(positions, normals, indices, new(0, half, 0), t1, t0, Vector3.UnitY);
            Triangle(positions, normals, indices, new(0, -half, 0), b0, b1, -Vector3.UnitY);
        }
        return new MeshPrimitive { Positions = [.. positions], Normals = [.. normals], Indices = [.. indices], Material = material };
    }

    /// <summary>
    /// Smooth cylinder or cone along Y, centred on the origin, with UVs (u around, v up) for the engine's bark and
    /// foliage textures; the model descriptors' trunks and crowns use it.
    /// </summary>
    internal static MeshPrimitive SmoothCylinder(float height, float bottomRadius, float topRadius, int sides, Material? material)
    {
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var uvs = new List<Vector2>();
        var indices = new List<uint>();
        float half = height / 2, slope = (bottomRadius - topRadius) / height;
        for (var i = 0; i <= sides; i++)
        {
            var angle = MathF.Tau * i / sides;
            float c = MathF.Cos(angle), s = MathF.Sin(angle);
            var normal = Vector3.Normalize(new Vector3(c, slope, s));
            positions.Add(new(c * bottomRadius, -half, s * bottomRadius));
            positions.Add(new(c * topRadius, half, s * topRadius));
            normals.AddRange([normal, normal]);
            uvs.AddRange([new((float)i / sides, 0), new((float)i / sides, 1)]);
        }
        for (uint i = 0; i < sides; i++)
        {
            uint b0 = i * 2, t0 = b0 + 1, b1 = b0 + 2, t1 = b0 + 3;
            Oriented(positions, indices, b0, b1, t1, normals[(int)b0] + normals[(int)b1]);
            Oriented(positions, indices, b0, t1, t0, normals[(int)b0] + normals[(int)b1]);
        }
        foreach (var (radius, y, normal) in new[] { (bottomRadius, -half, -Vector3.UnitY), (topRadius, half, Vector3.UnitY) })
        {
            if (radius <= 0) continue;
            var centre = (uint)positions.Count;
            positions.Add(new(0, y, 0));
            normals.Add(normal);
            uvs.Add(new(.5f, .5f));
            for (var i = 0; i <= sides; i++)
            {
                var angle = MathF.Tau * i / sides;
                positions.Add(new(MathF.Cos(angle) * radius, y, MathF.Sin(angle) * radius));
                normals.Add(normal);
                uvs.Add(new(.5f + MathF.Cos(angle) / 2, .5f + MathF.Sin(angle) / 2));
            }
            for (uint i = 0; i < sides; i++) Oriented(positions, indices, centre, centre + 1 + i, centre + 2 + i, normal);
        }
        var primitive = new MeshPrimitive { Positions = [.. positions], Normals = [.. normals], Indices = [.. indices], Material = material };
        primitive.TexCoords.Add([.. uvs]);
        return primitive;
    }

    /// <summary>A ring on the horizontal plane centred on the origin, as Babylon.js CreateTorus measures it.</summary>
    internal static MeshPrimitive Torus(float diameter, float thickness, int sides, Material? material)
    {
        const int Ring = 8;
        var positions = new List<Vector3>();
        var normals = new List<Vector3>();
        var indices = new List<uint>();
        for (var i = 0; i <= sides; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / sides);
            for (var j = 0; j <= Ring; j++)
            {
                var (up, outward) = MathF.SinCos(MathF.Tau * j / Ring);
                var normal = new Vector3(cos * outward, up, sin * outward);
                positions.Add(new Vector3(cos, 0, sin) * (diameter / 2) + normal * (thickness / 2));
                normals.Add(normal);
            }
        }
        for (uint i = 0; i < sides; i++)
        {
            for (uint j = 0; j < Ring; j++)
            {
                uint a = i * (Ring + 1) + j, b = a + Ring + 1, c = b + 1, d = a + 1;
                var normal = normals[(int)a] + normals[(int)c];
                Oriented(positions, indices, a, b, c, normal);
                Oriented(positions, indices, a, c, d, normal);
            }
        }
        return new MeshPrimitive { Positions = [.. positions], Normals = [.. normals], Indices = [.. indices], Material = material };
    }

    // Adds a triangle wound counter-clockwise as seen from the side its normal points to.
    private static void Oriented(List<Vector3> positions, List<uint> indices, uint a, uint b, uint c, Vector3 normal)
    {
        var face = Vector3.Cross(positions[(int)b] - positions[(int)a], positions[(int)c] - positions[(int)a]);
        if (Vector3.Dot(face, normal) >= 0) indices.AddRange([a, b, c]);
        else indices.AddRange([a, c, b]);
    }

    // Counter-clockwise front faces seen from outside, as glTF expects.
    private static void Quad(List<Vector3> positions, List<Vector3> normals, List<uint> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal)
    {
        var start = (uint)positions.Count;
        positions.AddRange([a, b, c, d]);
        normals.AddRange([normal, normal, normal, normal]);
        indices.AddRange([start, start + 2, start + 1, start, start + 3, start + 2]);
    }

    private static void Triangle(List<Vector3> positions, List<Vector3> normals, List<uint> indices, Vector3 a, Vector3 b, Vector3 c, Vector3 normal)
    {
        var start = (uint)positions.Count;
        positions.AddRange([a, b, c]);
        normals.AddRange([normal, normal, normal]);
        var face = Vector3.Cross(b - a, c - a);
        if (Vector3.Dot(face, normal) >= 0) indices.AddRange([start, start + 1, start + 2]);
        else indices.AddRange([start, start + 2, start + 1]);
    }
}
