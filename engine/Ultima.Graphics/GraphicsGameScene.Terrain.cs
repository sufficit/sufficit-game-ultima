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
        if (material.Terrain is { } terrain && terrain.Layers.Exists(layer => layer.Detail))
        {
            var shifted = new Vector2[vertices];
            for (var i = 0; i < vertices; i++)
            {
                var (u, v) = TerrainGroundSplat.GrainShift(positions[i].Y);
                shifted[i] = uvs[i] + new Vector2((float)u, (float)v);
            }
            primitive.TexCoords.Add(shifted);
        }
        var mesh = new Mesh { Name = name };
        mesh.Primitives.Add(primitive);
        return mesh;
    }

    // Which chunk to drop, build or build again next; the scene builds and draws it.
    private readonly WorldChunkQueue _chunkQueue = new();
    private readonly Dictionary<(int X, int Z), Node> _chunks = [];
    // Same palette texture as the Babylon.js chunks: 128 texels for the 32 m chunk (0.25 m each) plus a 4 texel gutter
    // sampled from the neighbours, so edges match across chunks.
    private const int PaletteTexels = 128, PaletteGutter = 4;

    // The ground tiles, shared by every chunk: grass, dirt and, when it loaded, the lawn surface.
    private Texture[]? _groundTiles;

    /// <summary>
    /// Switches the ground to the detailed materials: grass, dirt and optional lawn tiles (RGBA,
    /// <paramref name="tileSize"/> squared each), repeated by the GPU and blended by the palette masks.
    /// Marks the window for the streaming to rebuild, so every chunk gets the new material.
    /// </summary>
    internal void UseGroundTiles(byte[] tiles, int tileSize)
    {
        string[] names = ["ground-grass", "ground-dirt", "ground-lawn"];
        var bytes = tileSize * tileSize * 4;
        var count = Math.Min(names.Length, tiles.Length / bytes);
        if (count < 2) throw new ArgumentException("The grass and dirt tiles are required.", nameof(tiles));
        var textures = new Texture[count];
        for (var i = 0; i < count; i++)
        {
            var image = Image.FromPixels(tileSize, tileSize, tiles.AsSpan(i * bytes, bytes), name: names[i]);
            textures[i] = new Texture { Name = names[i], Image = image, Sampler = new Sampler() };
        }
        var grain = TerrainGroundSplat.GrainTile(tiles.AsSpan(bytes, bytes));
        _groundGrain = new Texture
        {
            Name = "ground-grain",
            Image = Image.FromPixels(tileSize, tileSize, grain, name: "ground-grain"),
            Sampler = new Sampler(),
        };
        _groundTiles = textures;
        _raster = null;
        // The palette ground stays until the streaming replaces it, nearest first and a few rows per frame: painting even
        // one whole chunk in a frame would hold it.
        _chunkQueue.MarkAll(_chunks);
    }

    private Texture? _groundGrain;

    /// <summary>Chunks currently in the scene.</summary>
    internal int ChunkCount => _chunks.Count;

    // Fills the whole window at once, so the first frame already has ground under the player.
    private void FillTerrain()
    {
        while (StreamTerrain(whole: true)) { }
    }

    // The ground material of one chunk: the engine's palette (TerrainPalette, with the world paints) as base colour and,
    // once the tiles are loaded, the tiles layered over it by a splat of the same size.
    // The first image row is the chunk's smallest Z, where V is 0, so V is not mirrored.
    private Material ChunkMaterial(int cx, int cz, PaintedChunk? painted = null)
    {
        const int size = PaletteTexels + 2 * PaletteGutter;
        var tiles = _groundTiles;
        var planes = painted?.Planes ?? _world.Ground.Palette.Rasterize(cx, cz, PaletteTexels, PaletteGutter, tiles is not null);
        var material = new Material { Name = $"ground-{cx}-{cz}", MetallicFactor = 0, RoughnessFactor = GroundRoughness };
        // The layers share the sampler of layer 0, which must repeat; the gutter keeps the palette's own edges apart.
        var palette = ChunkTexture($"palette-{cx}-{cz}", planes.AsSpan(0, size * size * 4),
            tiles is null ? TextureWrap.ClampToEdge : TextureWrap.Repeat);
        if (tiles is null)
        {
            material.BaseColorTexture = palette;
            return material;
        }

        var lawn = tiles.Length > 2;
        // A splat has four channels: on dug chunks the stone grain takes the grass tile's, which the lawn mostly covers.
        var blend = painted?.Blend;
        var grain = blend?.Grain ?? HasGrain(planes);
        var layers = new TerrainLayers
        {
            Splat = ChunkTexture($"splat-{cx}-{cz}", blend?.Data ?? TerrainGroundSplat.Weights(planes, size, lawn, grain), TextureWrap.ClampToEdge),
        };
        layers.Layers.Add(new TerrainLayer { Name = "palette", BaseColor = palette, Roughness = GroundRoughness });
        if (grain)
        {
            var stones = TileLayer(_groundGrain!, cx, cz, TerrainGroundSplat.GrainMetres);
            stones.Detail = true;
            stones.BaseColor!.TexCoord = 1; // Shifted with height by ChunkMesh.
            stones.Color = new(3.13f); // 1.68, the grain tile's divisor, in linear light.
            layers.Layers.Add(stones);
        }
        else layers.Layers.Add(TileLayer(tiles[0], cx, cz, TerrainGroundSplat.TileMetres));
        layers.Layers.Add(TileLayer(tiles[1], cx, cz, TerrainGroundSplat.StonyMetres));
        if (lawn)
        {
            // The Babylon.js tint (.95, 1.12, .94), there applied to sRGB values, in linear light.
            var surface = TileLayer(tiles[2], cx, cz, TerrainGroundSplat.LawnMetres);
            surface.Color = new(.893f, 1.283f, .873f);
            layers.Layers.Add(surface);
        }
        material.Terrain = layers;
        return material;
    }

    private const float GroundRoughness = .92f;

    private bool HasGrain(byte[] planes) => _groundTiles is { Length: > 2 } && _groundGrain is not null &&
        TerrainGroundSplat.HasCuts(planes, PaletteTexels + 2 * PaletteGutter);

    private static TextureReference ChunkTexture(string name, ReadOnlySpan<byte> pixels, TextureWrap wrap)
    {
        const int size = PaletteTexels + 2 * PaletteGutter;
        const float scale = (float)PaletteTexels / size, offset = (float)PaletteGutter / size;
        return new TextureReference
        {
            Texture = new Texture
            {
                Name = name,
                Image = Image.FromPixels(size, size, pixels, name: name),
                Sampler = new Sampler { WrapS = wrap, WrapT = wrap },
            },
            Transform = new TextureTransform(new Vector2(offset, offset), 0, new Vector2(scale, scale)),
        };
    }

    // A shared tile over one chunk, started where the neighbouring chunk's pattern ends.
    private static TerrainLayer TileLayer(Texture tile, int cx, int cz, double metres) => new()
    {
        Name = tile.Name,
        BaseColor = new TextureReference
        {
            Texture = tile,
            Transform = new TextureTransform(new Vector2((float)TerrainGroundSplat.Phase(cx, metres),
                (float)TerrainGroundSplat.Phase(cz, metres)), 0, Vector2.One),
        },
        Roughness = GroundRoughness,
        Scale = new Vector2((float)(TerrainSurface.Chunk / metres)),
    };

    // Keeps the window centred on the player: drops chunks that left it and builds the nearest missing chunk.
    // Returns whether it built one; the frame loop calls it once per frame so building never stalls a frame for long.
    // The colours are most of a chunk's cost, so a chunk at the rim of the window is painted over several frames before
    // it is built, after its heights are sampled the same way; edited chunks and the ground next to the player are
    // built at once.
    private bool StreamTerrain(bool whole = false)
    {
        _chunkQueue.CentreOn(_sim.X, _sim.Z);
        // Removing entries keeps a dictionary's enumeration valid, so the frame needs no copy of the keys.
        foreach (var (key, _) in _chunks)
            if (_chunkQueue.Left(key)) RemoveChunk(key);
        _terrainParts.Mark(TerrainWindow);

        // An edited chunk keeps its old mesh until the new one is built, so the ground never has a hole in it
        // (a click or a camera ray in that frame still meets terrain).
        if (_chunkQueue.TakeStale(_chunks) is { } stale)
        {
            ReplaceChunk(stale, null, null);
            return true;
        }

        if (_chunkQueue.NearestMissing(_chunks) is not { } chunk) return RepaintChunk();

        PaintedChunk? painted = null;
        if (!whole && _chunkQueue.CanWait(chunk))
        {
            // The nearest missing chunk may change while the player walks: finish the one started if it is still wanted.
            if (_raster is not null && !_chunks.ContainsKey((_raster.X, _raster.Z)) &&
                _chunkQueue.Wants((_raster.X, _raster.Z)))
                chunk = (_raster.X, _raster.Z);
            else StartPainting(chunk);
            painted = AdvancePainting();
            if (painted is null) return true;
        }

        // The engine's shared surface, with the world edits, sculpts and tunnels; Build also registers the rendered
        // triangles for the camera trace (TerrainVisibleGround), as in the Babylon.js game.
        var mesh = BuildChunkMesh(chunk.X, chunk.Z, painted, painted is null ? null : _heights);
        // A chunk built at once leaves the heights of the one still being painted for its next frames.
        if (painted is not null) _heights = null;
        Scene.Meshes.Add(mesh);
        _chunks[chunk] = Scene.Add(new Node(mesh.Name) { Mesh = mesh });
        if (_world.Ground.HasTunnel(chunk.X, chunk.Z)) _volumeChunks.Add(chunk);
        RefreshGrassForChunk(chunk.X, chunk.Z);
        _chunkParts.Mark(ChunkGrass);
        _chunkParts.End();
        return true;
    }

    // Advances the chunk to paint again, a few rows per frame; returns whether there was one.
    private bool RepaintChunk()
    {
        (int X, int Z)? started = _raster is null ? null : (_raster.X, _raster.Z);
        if (_chunkQueue.NextRepaint(_chunks, started) is not { } key)
        {
            _raster = null;
            return false;
        }

        if (key != started) StartPainting(key);
        if (AdvancePainting() is not { } painted) return true;
        _chunkQueue.Painted(key);
        ReplaceChunk(key, painted, _heights);
        _heights = null;
        return true;
    }

    private void StartPainting((int X, int Z) chunk)
    {
        _raster = new(_world.Ground.Palette, chunk.X, chunk.Z, PaletteTexels, PaletteGutter, _groundTiles is not null);
        _heights = new(_world.Ground.Surface, chunk.X, chunk.Z);
        _blend = null;
        _terrainParts.Mark(TerrainStart);
    }

    // One frame of the chunk being painted: its heights first, then its colours and last the
    // weights of its tiles. Returns the paint once complete.
    private PaintedChunk? AdvancePainting()
    {
        if (_heights is { Ready: false })
        {
            _heights.Advance(HeightRows, HeightMilliseconds);
            _terrainParts.Mark(TerrainHeights);
            return null;
        }
        var coloured = _raster!.Advance(RasterRows, RasterMilliseconds);
        _terrainParts.Mark(TerrainColours);
        if (!coloured) return null;
        var planes = _raster.Data;
        if (_groundTiles is { } tiles)
        {
            if (_blend is null)
            {
                _blend = new(planes, PaletteTexels + 2 * PaletteGutter, tiles.Length > 2, HasGrain(planes));
                _terrainParts.Mark(TerrainBlend);
                return null;
            }
            var blended = _blend.Advance(BlendRows);
            _terrainParts.Mark(TerrainBlend);
            if (!blended) return null;
        }
        var painted = new PaintedChunk(planes, _blend);
        _raster = null;
        _blend = null;
        return painted;
    }

    // Builds a chunk again in place; the old mesh leaves the scene only once the new one is in it.
    private void ReplaceChunk((int X, int Z) key, PaintedChunk? painted, TerrainMesh.Heights? heights)
    {
        var old = _chunks[key];
        var rebuilt = BuildChunkMesh(key.X, key.Z, painted, heights);
        Scene.Meshes.Add(rebuilt);
        _chunks[key] = Scene.Add(new Node(rebuilt.Name) { Mesh = rebuilt });
        _volumeChunks.Remove(key);
        if (_world.Ground.HasTunnel(key.X, key.Z)) _volumeChunks.Add(key);
        Scene.Nodes.Remove(old);
        Scene.Meshes.Remove(old.Mesh!);
        RefreshGrassForChunk(key.X, key.Z);
        _chunkParts.Mark(ChunkGrass);
        _chunkParts.End();
    }

    // What a frame spends on the ground, chunk built or not; the frame loop begins it, marks the build and ends it.
    private readonly WorldFrameParts _terrainParts = new("window", "start", "heights", "colours", "blend", "build");
    private const int TerrainWindow = 0, TerrainStart = 1, TerrainHeights = 2, TerrainColours = 3, TerrainBlend = 4, TerrainBuild = 5;

    // What the frame that builds a chunk spends, for the measurement panel; the caller marks the grass and ends it.
    private readonly WorldFrameParts _chunkParts = new("surface", "material", "mesh", "excavation", "grass");
    private const int ChunkSurface = 0, ChunkPaint = 1, ChunkGeometry = 2, ChunkDigging = 3, ChunkGrass = 4;

    private Mesh BuildChunkMesh(int cx, int cz, PaintedChunk? painted, TerrainMesh.Heights? heights = null)
    {
        _chunkParts.Begin();
        // The mesh and the excavation read the same grid. A tunnel's mesh samples its own.
        if (!_world.Ground.HasTunnel(cx, cz)) heights ??= new(_world.Ground.Surface, cx, cz);
        var bytes = _world.Ground.BuildChunk(cx, cz, heights);
        _chunkParts.Mark(ChunkSurface);
        var material = ChunkMaterial(cx, cz, painted);
        _chunkParts.Mark(ChunkPaint);
        var mesh = ChunkMesh(bytes, material, $"ground-{cx}-{cz}");
        _chunkParts.Mark(ChunkGeometry);
        AddExcavation(mesh, cx, cz, heights?.Complete());
        _chunkParts.Mark(ChunkDigging);
        return mesh;
    }

    // The chunk being painted; an edit of the ground discards it. 136 rows take 17 frames
    // where they are cheap; a frame stops at the time limit where they are not, or on a slow machine.
    private TerrainPalette.Raster? _raster;
    private const int RasterRows = 8;
    private const double RasterMilliseconds = 4;
    // The tile weights of the chunk being painted, started once its raster is complete: 136 rows take eight frames.
    private TerrainGroundBlend? _blend;
    private const int BlendRows = 17;
    // The heights of the chunk being painted, created with its raster: 67 rows take nine frames,
    // and the fine samples around excavations some more. A frame stops at the time limit, as with the colours.
    private TerrainMesh.Heights? _heights;
    private const int HeightRows = 8;
    private const double HeightMilliseconds = 4;

    // Chunks whose drawn mesh is the volumetric one (a tunnel passes through), as built.
    private readonly HashSet<(int X, int Z)> _volumeChunks = [];

    // Removing the node and its mesh lets the renderer release the GPU buffers.
    private void RemoveChunk((int X, int Z) key)
    {
        var node = _chunks[key];
        _chunks.Remove(key);
        _volumeChunks.Remove(key);
        Scene.Nodes.Remove(node);
        Scene.Meshes.Remove(node.Mesh!);
        _world.Ground.Visible.Forget(key.X, key.Z);
    }
}
