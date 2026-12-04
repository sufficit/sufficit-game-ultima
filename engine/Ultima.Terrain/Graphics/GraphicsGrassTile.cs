using System.Numerics;
using System.Runtime.InteropServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal static class GraphicsGrassTile
{
    // Compact ribbons carry a separate world-space root for every blade. The two morph targets
    // encode horizontal bend in metres per m/s, so a tile shares its breeze without sharing its roots.
    internal static Mesh Build(string name, double[] samples, Material material, Func<double, double, double> groundAt)
    {
        var bytes = TerrainGrassModel.Build(samples, TerrainGrassModel.Tier.Compact, groundAt).AsSpan();
        var counts = MemoryMarshal.Cast<byte, uint>(bytes[..8]);
        int vertices = (int)counts[0], indexCount = (int)counts[1];
        var floats = MemoryMarshal.Cast<byte, float>(bytes.Slice(8, vertices * 13 * 4));
        var positions = new Vector3[vertices];
        var normals = new Vector3[vertices];
        var colors = new Vector4[vertices];
        var bendX = new Vector3[vertices];
        var bendZ = new Vector3[vertices];
        for (var i = 0; i < vertices; i++)
        {
            int p = i * 3, n = vertices * 3 + p, c = vertices * 6 + i * 4;
            positions[i] = new(floats[p], floats[p + 1], -floats[p + 2]);
            normals[i] = new(floats[n], floats[n + 1], -floats[n + 2]);
            colors[i] = new(floats[c], floats[c + 1], floats[c + 2], floats[c + 3]);
            var height = Math.Max(0, floats[p + 1] - floats[vertices * 10 + p + 1]);
            var flex = .72f * height * height;
            bendX[i] = new(flex, 0, 0);
            bendZ[i] = new(0, 0, flex);
        }

        // The ribbons are in engine space; mirroring Z for Graphics flips the winding.
        var source = MemoryMarshal.Cast<byte, ushort>(bytes.Slice(8 + vertices * 13 * 4, indexCount * 2));
        var indices = new uint[indexCount];
        for (var i = 0; i + 2 < indexCount; i += 3)
            (indices[i], indices[i + 1], indices[i + 2]) = (source[i], source[i + 2], source[i + 1]);

        var primitive = new MeshPrimitive { Positions = positions, Normals = normals, Colors = colors, Indices = indices, Material = material };
        primitive.Targets.Add(new MorphTarget { Positions = bendX });
        primitive.Targets.Add(new MorphTarget { Positions = bendZ });
        var mesh = new Mesh { Name = name, MorphWeights = new float[2] };
        mesh.Primitives.Add(primitive);
        return mesh;
    }

    internal static void SetWind(Mesh mesh, Vector3 velocity)
    {
        mesh.MorphWeights[0] = velocity.X;
        mesh.MorphWeights[1] = velocity.Z;
    }
}
