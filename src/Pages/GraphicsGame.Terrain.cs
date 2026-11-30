using System.Numerics;
using System.Runtime.InteropServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Terrain;

namespace Ultima.Pages;

public partial class GraphicsGame
{
    // Babylon.js and the engine use a left-handed world (+Z forward); Sufficit.Graphics follows glTF
    // (right-handed). Mirroring Z keeps the same picture.
    internal static Vector3 ToGraphics(double x, double y, double z) => new((float)x, (float)y, (float)-z);

    // Converts one chunk from the TerrainMesh.Build byte layout into a Graphics mesh.
    internal static Mesh ChunkMesh(byte[] bytes, Material material, string name)
    {
        var words = MemoryMarshal.Cast<byte, uint>(bytes);
        var values = MemoryMarshal.Cast<byte, float>(bytes);
        int vertices = (int)words[0], count = (int)words[1];
        var positions = new Vector3[vertices];
        var normals = new Vector3[vertices];
        var uvs = new Vector2[vertices];
        for (var i = 0; i < vertices; i++)
        {
            positions[i] = new(values[3 + i * 3], values[4 + i * 3], -values[5 + i * 3]);
            var n = 3 + vertices * 3 + i * 3;
            normals[i] = new(values[n], values[n + 1], -values[n + 2]);
            var u = 3 + vertices * 6 + i * 2;
            uvs[i] = new(values[u], values[u + 1]);
        }
        var indexStart = 3 + vertices * 8;
        var indices = new uint[count];
        // Babylon.js treats clockwise triangles as front faces; mirroring Z turns them into the
        // counter-clockwise front faces of glTF, so the index order is kept.
        words.Slice(indexStart, count).CopyTo(indices);
        var primitive = new MeshPrimitive { Positions = positions, Normals = normals, Indices = indices, Material = material };
        primitive.TexCoords.Add(uvs);
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        return mesh;
    }

    // The 5 by 5 chunk window around the origin that the game streams first.
    internal static Scene TerrainScene(TerrainSurface surface, int radius, out int triangles)
    {
        var scene = new Scene { Name = "ultima-terrain" };
        var ground = new Material
        {
            Name = "ground",
            BaseColorFactor = new Vector4(.36f, .45f, .30f, 1),
            MetallicFactor = 0,
            RoughnessFactor = .92f,
        };
        scene.Materials.Add(ground);
        triangles = 0;
        for (var cz = -radius; cz <= radius; cz++)
        for (var cx = -radius; cx <= radius; cx++)
        {
            var mesh = ChunkMesh(TerrainMesh.Build(surface, cx, cz), ground, $"ground-{cx}-{cz}");
            triangles += mesh.Primitives[0].Indices!.Length / 3;
            scene.Meshes.Add(mesh);
            scene.Add(new Node(mesh.Name) { Mesh = mesh });
        }
        return scene;
    }
}
