using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal static class GraphicsGrassTile
{
    // The flexible joint moves 7.2 mm per m/s. Rising from the individual root to 10 cm
    // grows its blend weight quadratically, so both wind axes leave rooted vertices still.
    private const float TipBend = .0072f;

    internal static Node Build(string name, double[] samples, Material material, Func<double, double, double> groundAt) =>
        Decode(name, TerrainGrassModel.Build(samples, TerrainGrassModel.Tier.Compact, groundAt), material, false);

    /// <summary>One triangle per clump for the far ring, with neither wind nor shadows.</summary>
    internal static Node BuildFar(string name, double[] samples, Material material, Func<double, double, double> groundAt)
    {
        var node = Decode(name, TerrainGrassModel.Build(samples, TerrainGrassModel.Tier.Far, groundAt), material, false, false);
        // An empty shadow mesh casts nothing.
        node.ShadowMesh = new Mesh { Name = name + ":shadow" };
        return node;
    }

    internal static Node BuildLawn(string name, TerrainLawnTemplate template, double[] samples, Material material,
        Func<double, double, double> groundAt)
    {
        // The tile's bytes only live until they are decoded: over a megabyte each, so walking reuses one buffer.
        var size = TerrainLawn.ByteCount(template, samples.Length / 6);
        var buffer = ArrayPool<byte>.Shared.Rent(size);
        try
        {
            var bytes = buffer.AsSpan(0, size);
            TerrainLawn.Write(template, samples, groundAt, bytes);
            var node = Decode(name, bytes, material, true);
            // The planted lawn receives shadows but casts none, which spares the cascades its cutout blades.
            node.ShadowMesh = new Mesh { Name = name + ":shadow" };
            return node;
        }
        finally { ArrayPool<byte>.Shared.Return(buffer); }
    }

    internal static TerrainLawnTemplate PrepareLawn(MeshPrimitive primitive, Vector2[] uvs)
    {
        var positions = new double[primitive.VertexCount * 3];
        var atlas = new double[primitive.VertexCount * 2];
        for (var i = 0; i < primitive.VertexCount; i++)
        {
            var p = primitive.Positions[i];
            (positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]) = (p.X, p.Y, -p.Z);
            (atlas[i * 2], atlas[i * 2 + 1]) = (uvs[i].X, uvs[i].Y);
        }
        return TerrainLawnTemplate.From(positions, atlas, Array.ConvertAll(primitive.GetTriangleIndices(), index => (int)index));
    }

    private static Node Decode(string name, ReadOnlySpan<byte> bytes, Material material, bool lawn, bool wind = true)
    {
        int headerBytes = lawn ? 12 : 8, columns = lawn ? 15 : 13;
        var header = MemoryMarshal.Cast<byte, uint>(bytes[..headerBytes]);
        int vertices = (int)header[0], indexCount = (int)header[1];
        int attributesBytes = vertices * columns * sizeof(float);
        var floats = MemoryMarshal.Cast<byte, float>(bytes.Slice(headerBytes, attributesBytes));
        var positions = new Vector3[vertices];
        var normals = new Vector3[vertices];
        var colors = new Vector4[vertices];
        var joints = new JointIndices[vertices];
        var weights = new Vector4[vertices];
        var uvs = lawn ? new Vector2[vertices] : null;
        // Height above the own root, which lets the renderer shrink each blade where the lawn covers the same ground.
        var heights = lawn ? null : new Vector2[vertices];
        for (var i = 0; i < vertices; i++)
        {
            int p = i * 3, n = vertices * 3 + p, c = vertices * 6 + i * 4;
            positions[i] = new(floats[p], floats[p + 1], -floats[p + 2]);
            normals[i] = new(floats[n], floats[n + 1], -floats[n + 2]);
            colors[i] = new(floats[c], floats[c + 1], floats[c + 2], floats[c + 3]);
            var rise = floats[p + 1] - floats[vertices * 10 + p + 1];
            if (heights is not null) heights[i] = new(rise, 0);
            var height = Math.Clamp(rise * 10, 0, 1);
            var weight = height * height;
            joints[i] = new JointIndices(0, 1, 0, 0);
            weights[i] = new(1 - weight, weight, 0, 0);
            if (uvs is not null)
            {
                var u = vertices * 13 + i * 2;
                uvs[i] = new(floats[u], floats[u + 1]);
            }
        }

        var source = bytes[(headerBytes + attributesBytes)..];
        var indices = new uint[indexCount];
        if (lawn && header[2] == 4) MemoryMarshal.Cast<byte, uint>(source).CopyTo(indices);
        else
        {
            var narrow = MemoryMarshal.Cast<byte, ushort>(source);
            for (var i = 0; i < indices.Length; i++) indices[i] = narrow[i];
        }
        // The procedural source uses engine winding; the authored indices came from glTF.
        if (!lawn)
            for (var i = 0; i + 2 < indices.Length; i += 3) (indices[i + 1], indices[i + 2]) = (indices[i + 2], indices[i + 1]);

        var primitive = new MeshPrimitive { Positions = positions, Normals = normals, Colors = colors, Indices = indices,
            Joints = wind ? joints : null, Weights = wind ? weights : null, Material = material };
        if (uvs is not null) primitive.TexCoords.Add(uvs);
        if (heights is not null)
        {
            primitive.TexCoords.Add(new Vector2[vertices]);
            primitive.TexCoords.Add(heights);
        }
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        if (!wind) return new Node(name) { Mesh = mesh };
        var bounds = primitive.Bounds;
        return WithWind(name, mesh, bounds.Min, bounds.Max);
    }

    private static Node WithWind(string name, Mesh mesh, Vector3 min, Vector3 max)
    {
        // Opposite corners give the renderer conservative skinned bounds. Inverse binds
        // cancel the starting translations; only the moving joint's wind offset deforms the mesh.
        var skin = new Skin { InverseBindMatrices = [Matrix4x4.CreateTranslation(-min), Matrix4x4.CreateTranslation(-max)] };
        var node = new Node(name) { Mesh = mesh, Skin = skin };
        skin.Joints.Add(node.AddChild(new Node { Translation = min }));
        skin.Joints.Add(node.AddChild(new Node { Translation = max }));
        return node;
    }

    internal static void SetWind(Node tile, Vector3 velocity)
    {
        var skin = tile.Skin!;
        skin.Joints[1].Translation = -skin.InverseBindMatrices[1].Translation + new Vector3(velocity.X, 0, velocity.Z) * TipBend;
    }
}
