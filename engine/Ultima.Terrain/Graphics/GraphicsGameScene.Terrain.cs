using System.Numerics;
using System.Runtime.InteropServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine and Babylon.js use a left-handed world (+Z forward); Sufficit.Graphics follows glTF (right-handed).
    // Mirroring Z keeps the same picture.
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
        // Babylon.js treats clockwise triangles as front faces; mirroring Z turns them into the counter-clockwise
        // front faces of glTF, so the index order is kept.
        var indices = new uint[count];
        words.Slice(3 + vertices * 8, count).CopyTo(indices);
        var primitive = new MeshPrimitive { Positions = positions, Normals = normals, Indices = indices, Material = material };
        primitive.TexCoords.Add(uvs);
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        return mesh;
    }

    // The window the game streams around the player: 5 by 5 chunks, kept until a chunk is two chunks outside it.
    private const int ChunkView = 2;

    private readonly Dictionary<(int X, int Z), Node> _chunks = [];
    // Same palette texture as the Babylon.js chunks: 128 texels for the 32 m chunk (0.25 m each) plus a 4 texel gutter
    // sampled from the neighbours, so edges match across chunks.
    private const int PaletteTexels = 128, PaletteGutter = 4;
    // With the material tiles the texture is 512 texels plus a 16 texel gutter (DETAIL_TEX in the Babylon.js game).
    private const int DetailTexels = 512, DetailGutter = PaletteGutter * DetailTexels / PaletteTexels, GroundMaterials = 2;

    private byte[]? _groundTiles;
    private int _tileSize;

    /// <summary>
    /// Switches the ground to the detailed materials: grass and dirt tiles (RGBA, <paramref name="tileSize"/> squared each)
    /// blended by the palette masks. Rebuilds the window so every chunk gets the new texture.
    /// </summary>
    internal void UseGroundTiles(byte[] tiles, int tileSize)
    {
        (_groundTiles, _tileSize) = (tiles, tileSize);
        foreach (var key in _chunks.Keys.ToArray()) RemoveChunk(key);
        FillTerrain();
    }

    /// <summary>Chunks currently in the scene.</summary>
    internal int ChunkCount => _chunks.Count;

    // Fills the whole window at once, so the first frame already has ground under the player.
    private void FillTerrain()
    {
        while (StreamTerrain()) { }
    }

    // The RGBA texels of one chunk's ground, gutter included, and their size per side.
    private (byte[] Pixels, int Size) ChunkPixels(int cx, int cz)
    {
        var detailed = _groundTiles is not null;
        var (texels, gutter) = detailed ? (DetailTexels, DetailGutter) : (PaletteTexels, PaletteGutter);
        var size = texels + 2 * gutter;
        var pixels = BrowserExports.RasterizePalette(cx, cz, PaletteTexels, PaletteGutter, detailed);
        if (detailed)
        {
            const double metresPerTexel = (double)TerrainSurface.Chunk / DetailTexels;
            const double fromCenter = TerrainSurface.Chunk / 2d + DetailGutter * metresPerTexel;
            var origin = (cx * TerrainSurface.Chunk - fromCenter, cz * TerrainSurface.Chunk - fromCenter);
            pixels = TerrainGroundComposer.Compose(pixels, PaletteTexels + 2 * PaletteGutter, _groundTiles, _tileSize,
                GroundMaterials, size, origin, metresPerTexel);
        }
        return (pixels, size);
    }

    // The ground material of one chunk: the engine's palette (TerrainPalette, with the world paints) as base colour, with
    // the material tiles once they are loaded. Babylon.js uploads its canvas flipped (invertY), so V is mirrored here to
    // sample the same texels.
    private Material ChunkMaterial(int cx, int cz)
    {
        var (pixels, size) = ChunkPixels(cx, cz);
        var (texels, gutter) = _groundTiles is not null ? (DetailTexels, DetailGutter) : (PaletteTexels, PaletteGutter);
        var image = new Image { Name = $"palette-{cx}-{cz}", MimeType = "image/png", Data = TerrainPng.Encode(pixels, size, size) };
        var texture = new Texture
        {
            Name = image.Name,
            Image = image,
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        float scale = (float)texels / size, offset = (float)gutter / size;
        return new Material
        {
            Name = $"ground-{cx}-{cz}",
            BaseColorTexture = new TextureReference
            {
                Texture = texture,
                Transform = new TextureTransform(new Vector2(offset, 1 - offset), 0, new Vector2(scale, -scale)),
            },
            MetallicFactor = 0,
            RoughnessFactor = .92f,
        };
    }

    // Keeps the window centred on the player: drops chunks that left it and builds the nearest missing chunk.
    // Returns whether it built one; the frame loop calls it once per frame so building never stalls a frame for long.
    private bool StreamTerrain()
    {
        var centreX = (int)Math.Floor(_x / TerrainSurface.Chunk + .5);
        var centreZ = (int)Math.Floor(_z / TerrainSurface.Chunk + .5);
        foreach (var key in _chunks.Keys.Where(k => Math.Max(Math.Abs(k.X - centreX), Math.Abs(k.Z - centreZ)) > ChunkView + 1).ToArray())
            RemoveChunk(key);

        // An edited chunk keeps its old mesh until the new one is built, so the ground never has a hole in it
        // (a click or a camera ray in that frame still meets terrain).
        _staleChunks.RemoveWhere(key => !_chunks.ContainsKey(key));
        if (_staleChunks.Count > 0)
        {
            var stale = _staleChunks.MinBy(key => (key.X - centreX) * (key.X - centreX) + (key.Z - centreZ) * (key.Z - centreZ));
            _staleChunks.Remove(stale);
            var old = _chunks[stale];
            var rebuilt = ChunkMesh(BrowserExports.Build(stale.X, stale.Z), ChunkMaterial(stale.X, stale.Z), $"ground-{stale.X}-{stale.Z}");
            AddExcavation(rebuilt, stale.X, stale.Z);
            Scene.Meshes.Add(rebuilt);
            _chunks[stale] = Scene.Add(new Node(rebuilt.Name) { Mesh = rebuilt });
            _volumeChunks.Remove(stale);
            if (BrowserExports.HasVolume(stale.X, stale.Z)) _volumeChunks.Add(stale);
            Scene.Nodes.Remove(old);
            Scene.Meshes.Remove(old.Mesh!);
            RefreshGrassForChunk(stale.X, stale.Z);
            return true;
        }

        (int X, int Z)? nearest = null;
        var best = int.MaxValue;
        for (var dz = -ChunkView; dz <= ChunkView; dz++)
        for (var dx = -ChunkView; dx <= ChunkView; dx++)
        {
            var key = (centreX + dx, centreZ + dz);
            var distance = dx * dx + dz * dz;
            if (distance < best && !_chunks.ContainsKey(key)) (nearest, best) = (key, distance);
        }
        if (nearest is not { } chunk) return false;
        // The engine's shared surface, with the world edits, sculpts and tunnels; Build also registers the rendered
        // triangles for the camera trace (TerrainVisibleGround), as in the Babylon.js game.
        var bytes = BrowserExports.Build(chunk.X, chunk.Z);
        var mesh = ChunkMesh(bytes, ChunkMaterial(chunk.X, chunk.Z), $"ground-{chunk.X}-{chunk.Z}");
        AddExcavation(mesh, chunk.X, chunk.Z);
        Scene.Meshes.Add(mesh);
        _chunks[chunk] = Scene.Add(new Node(mesh.Name) { Mesh = mesh });
        if (BrowserExports.HasVolume(chunk.X, chunk.Z)) _volumeChunks.Add(chunk);
        RefreshGrassForChunk(chunk.X, chunk.Z);
        return true;
    }

    // Removing the node and its mesh lets the renderer release the GPU buffers.
    private readonly HashSet<(int X, int Z)> _staleChunks = [];
    // Chunks whose drawn mesh is the volumetric one (a tunnel passes through), as built.
    private readonly HashSet<(int X, int Z)> _volumeChunks = [];

    private void RemoveChunk((int X, int Z) key)
    {
        var node = _chunks[key];
        _chunks.Remove(key);
        _volumeChunks.Remove(key);
        Scene.Nodes.Remove(node);
        Scene.Meshes.Remove(node.Mesh!);
        BrowserExports.ForgetChunkMesh(key.X, key.Z);
    }
}
