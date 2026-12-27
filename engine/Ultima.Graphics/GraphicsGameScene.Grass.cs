using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const int GrassTile = 8;
    private const double WorldHalf = 400;
    private readonly Dictionary<(int X, int Z), Node?> _grass = [];
    private readonly Material _grassMaterial = new()
    {
        Name = "garden-grass", BaseColorFactor = new(.86f, .93f, .82f, 1), EmissiveFactor = new(.06f, .10f, .03f),
        MetallicFactor = 0, RoughnessFactor = .85f, DoubleSided = true,
        PressResponse = GraphicsGrassPress.Response, GroundCoverDepth = .5f,
    };
    private double[]? _grassQuality;
    private int _grassDensity = 50, _grassNear = 100;

    private double[] GrassQuality => _grassQuality ??= WorldTerrainQuality.GrassValues(
        Humanoid.ResolveBody(null).Species, "dense", true, "", _grassDensity, _grassNear, 100);

    private void ApplyGrassOptions(int density, int near)
    {
        if (_grassDensity == density && _grassNear == near) return;
        if (_grassDensity != density) ClearGrass();
        (_grassDensity, _grassNear, _grassQuality) = (density, near, null);
    }

    private void ClearGrass()
    {
        foreach (var tiles in new[] { _grass, _lawn, _farGrass })
        {
            foreach (var node in tiles.Values)
                if (node is not null) Scene.Nodes.Remove(node);
            tiles.Clear();
        }
    }

    /// <summary>Procedural grass tiles drawn, for the measurement probe.</summary>
    internal int GrassCount => _grass.Values.Count(node => node is not null);

    /// <summary>Near grass tiles already examined that hold no blade, for the measurement probe.</summary>
    internal int GrassEmptyCount => _grass.Values.Count(node => node is null);

    /// <summary>Whether a near grass tile within reach still waits to be built, for the measurement probe.</summary>
    internal bool GrassPending =>
        WorldTileWindow.NearestMissing(_grass, _sim.X, _sim.Z, GrassTile, GrassQuality[0] + GrassTile) is not null;

    // With hold, the frame already built a terrain chunk: the next grass tile waits for the following frame.
    private void StreamGrass(bool hold)
    {
        var quality = GrassQuality;
        var hasLawn = _lawnMaterial is not null;
        // Tiles stream around the player, so both layers sink towards the end of their range around the player too.
        Scene.GroundCoverCenter = ToGraphics(_sim.X, 0, _sim.Z);
        _grassMaterial.GroundCoverRange = (float)quality[0];
        if (_lawnMaterial is { } lawnMaterial)
        {
            lawnMaterial.GroundCoverRange = (float)quality[4];
            // The grass stays shorter inside the lawn and grows back where the lawn ends.
            _grassMaterial.GroundCoverInnerRange = (float)quality[4];
        }
        if (hold) return;
        _coverParts.Begin();
        StreamCoverLayers(quality, hasLawn);
        _coverParts.End();
    }

    // What the frame spends on each layer of the ground cover, for the measurement panel.
    private readonly WorldFrameParts _coverParts = new("near", "lawn", "far");
    private const int CoverNear = 0, CoverLawn = 1, CoverFar = 2;

    // Keeps the layers progressing without building more than one tile in a frame.
    private void StreamCoverLayers(double[] quality, bool hasLawn)
    {
        if (hasLawn && _tickFrames % 3 == 1 && StreamLawn(quality)) return;
        var built = StreamGroundCover(_grass, GrassTile, quality[0], (int)quality[2], false);
        _coverParts.Mark(CoverNear);
        if (built || (hasLawn && _tickFrames % 3 != 1 && StreamLawn(quality))) return;
        StreamFarGrass(quality);
        _coverParts.Mark(CoverFar);
    }

    private bool StreamLawn(double[] quality)
    {
        var built = StreamGroundCover(_lawn, LawnTile, quality[4], (int)quality[5], true);
        _coverParts.Mark(CoverLawn);
        return built;
    }

    private bool StreamGroundCover(Dictionary<(int X, int Z), Node?> tiles, int size, double range, int divisions, bool lawn)
    {
        var reach = range + size * (lawn ? .72 : 1);
        var next = WorldTileWindow.NearestMissing(tiles, _sim.X, _sim.Z, size, reach);
        // Removing entries keeps a dictionary's enumeration valid, so the frame needs no copy of the tiles.
        foreach (var (key, node) in tiles)
        {
            var distance = double.Hypot((key.X + .5) * size - _sim.X, (key.Z + .5) * size - _sim.Z);
            if (distance > reach + (lawn ? size : 6)) RemoveGroundCover(tiles, key);
            else if (lawn && node is not null) node.Visible = distance <= reach;
        }
        if (next is not { } tile) return false;
        var samples = _world.Ground.Palette.BuildGrassTile(tile.X, tile.Z, divisions, WorldHalf, size);
        var name = $"{(lawn ? "lawn" : "grass")}-tile:{tile.X}:{tile.Z}";
        if (samples.Length == 0) tiles[tile] = null;
        else tiles[tile] = Scene.Add(lawn
            ? GraphicsGrassTile.BuildLawn(name, _lawnSource!, samples, _lawnMaterial!, GrassGround)
            : GraphicsGrassTile.Build(name, samples, _grassMaterial, GrassGround));
        return true;
    }

    // Brush bounds include terrain edits that affect eligibility as well as height.
    private void InvalidateGrass(double[] brushes)
    {
        InvalidateGroundCover(_grass, GrassTile, brushes);
        InvalidateGroundCover(_lawn, LawnTile, brushes);
        InvalidateGroundCover(_farGrass, FarGrassTile, brushes);
    }

    private void InvalidateGroundCover(Dictionary<(int X, int Z), Node?> tiles, int size, double[] brushes)
    {
        foreach (var key in tiles.Keys.ToArray())
        {
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (double.Hypot((key.X + .5) * size - brushes[i], (key.Z + .5) * size - brushes[i + 1]) > brushes[i + 2] + size) continue;
                RemoveGroundCover(tiles, key);
                break;
            }
        }
    }

    private double GrassGround(double x, double z) => _world.Ground.VisibleHeight(x, z, true, double.NaN, _playerSession.Body.KneeHeight);

    private void RefreshGrassForChunk(int chunkX, int chunkZ)
    {
        RefreshGroundCover(_grass, GrassTile, chunkX, chunkZ);
        RefreshGroundCover(_lawn, LawnTile, chunkX, chunkZ);
        RefreshGroundCover(_farGrass, FarGrassTile, chunkX, chunkZ);
    }

    // Include neighbouring tiles because strips and blades extend beyond their sample positions.
    private void RefreshGroundCover(Dictionary<(int X, int Z), Node?> tiles, int size, int chunkX, int chunkZ)
    {
        if (tiles.Count == 0) return;
        // Chunks are centred on their coordinates, and a tile size need not divide a chunk.
        int First(int chunk) => (int)Math.Floor((chunk - .5) * TerrainSurface.Chunk / size) - 1;
        int Last(int chunk) => (int)Math.Floor((chunk + .5) * TerrainSurface.Chunk / size);
        for (var z = First(chunkZ); z <= Last(chunkZ); z++)
        for (var x = First(chunkX); x <= Last(chunkX); x++)
            RemoveGroundCover(tiles, (x, z));
    }

    private void RemoveGroundCover(Dictionary<(int X, int Z), Node?> tiles, (int X, int Z) key)
    {
        if (tiles.Remove(key, out var node) && node is not null) Scene.Nodes.Remove(node);
    }

    private void ApplyGrassWind()
    {
        ApplyGroundCoverWind(_grass, GrassTile);
        ApplyGroundCoverWind(_lawn, LawnTile);
    }

    private void ApplyGroundCoverWind(Dictionary<(int X, int Z), Node?> tiles, int size)
    {
        var weather = Scene.Weather;
        foreach (var (tile, node) in tiles)
        {
            if (node is not { Visible: true }) continue;
            var center = ToGraphics((tile.X + .5) * size, 0, (tile.Z + .5) * size);
            GraphicsGrassTile.SetWind(node, weather.Wind.Velocity(center, weather.Time));
        }
    }
}
