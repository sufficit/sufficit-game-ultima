using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The engine keeps the tiles of each layer; the scene only draws, shows and removes them.
    private WorldCoverLayer<Node>? _nearTiles, _lawnTiles, _farTiles;
    private WorldCoverLayer<Node> NearTiles => _nearTiles ??= new(DropCover);
    private WorldCoverLayer<Node> LawnTiles => _lawnTiles ??= new(DropCover, ShowCover);
    private WorldCoverLayer<Node> FarTiles => _farTiles ??= new(DropCover, ShowCover);
    private void DropCover(Node node) => Scene.Nodes.Remove(node);
    private static void ShowCover(Node node, bool visible) => node.Visible = visible;

    private readonly Material _grassMaterial = new()
    {
        Name = "garden-grass", BaseColorFactor = new(WorldGrassBlade.Tint, 1), EmissiveFactor = WorldGrassBlade.Glow,
        MetallicFactor = 0, RoughnessFactor = WorldGrassBlade.NearRoughness, DoubleSided = true,
        PressResponse = WorldGrassBlade.PressResponse, GroundCoverDepth = .5f,
    };
    private double[]? _grassQuality;
    private int _grassDensity = 50, _grassNear = 100;

    private double[] GrassQuality => _grassQuality ??= WorldTerrainQuality.GrassValues(
        Humanoid.ResolveBody(null).Species, "dense", true, "", _grassDensity, _grassNear, 100);

    // The engine decides which tiles of each layer surround the player; the scene builds and draws them.
    private WorldCoverRing NearRing => WorldCoverRing.Near(GrassQuality[0]);
    private WorldCoverRing LawnRing => WorldCoverRing.Lawn(GrassQuality[4]);
    private WorldCoverRing FarRing => WorldCoverRing.Far(GrassQuality[1]);

    private void ApplyGrassOptions(int density, int near)
    {
        if (_grassDensity == density && _grassNear == near) return;
        if (_grassDensity != density) ClearGrass();
        (_grassDensity, _grassNear, _grassQuality) = (density, near, null);
    }

    private void ClearGrass()
    {
        NearTiles.Clear();
        LawnTiles.Clear();
        FarTiles.Clear();
    }

    /// <summary>Procedural grass tiles drawn, for the measurement probe.</summary>
    internal int GrassCount => NearTiles.Drawn;

    /// <summary>Near grass tiles already examined that hold no blade, for the measurement probe.</summary>
    internal int GrassEmptyCount => NearTiles.Empty;

    /// <summary>Whether a near grass tile within reach still waits to be built, for the measurement probe.</summary>
    internal bool GrassPending =>
        NearRing.NearestMissing(NearTiles.Tiles, _sim.X, _sim.Z) is not null;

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
        var lawnFirst = WorldCoverRing.LawnFirst(_tickFrames);
        if (hasLawn && lawnFirst && StreamLawn(quality)) return;
        var built = StreamGroundCover(NearTiles, NearRing, (int)quality[2], false);
        _coverParts.Mark(CoverNear);
        if (built || (hasLawn && !lawnFirst && StreamLawn(quality))) return;
        StreamFarGrass(quality);
        _coverParts.Mark(CoverFar);
    }

    private bool StreamLawn(double[] quality)
    {
        var built = StreamGroundCover(LawnTiles, LawnRing, (int)quality[5], true);
        _coverParts.Mark(CoverLawn);
        return built;
    }

    private bool StreamGroundCover(WorldCoverLayer<Node> tiles, WorldCoverRing ring, int divisions, bool lawn)
    {
        if (tiles.Advance(ring, _sim.X, _sim.Z) is not { } tile) return false;
        var samples = _world.Ground.Palette.BuildGrassTile(tile.X, tile.Z, divisions, WorldBounds.Half, ring.Size);
        var name = $"{(lawn ? "lawn" : "grass")}-tile:{tile.X}:{tile.Z}";
        tiles.Keep(tile, samples.Length == 0 ? null : Scene.Add(lawn
            ? GraphicsGrassTile.BuildLawn(name, _lawnSource!, samples, _lawnMaterial!, GrassGround)
            : GraphicsGrassTile.Build(name, samples, _grassMaterial, GrassGround)));
        return true;
    }

    // Brush bounds include terrain edits that affect eligibility as well as height.
    private void InvalidateGrass(double[] brushes)
    {
        NearTiles.Invalidate(NearRing, brushes);
        LawnTiles.Invalidate(LawnRing, brushes);
        FarTiles.Invalidate(FarRing, brushes);
    }

    private double GrassGround(double x, double z) => _world.Ground.VisibleHeight(x, z, true, double.NaN, _playerSession.Body.KneeHeight);

    private void RefreshGrassForChunk(int chunkX, int chunkZ)
    {
        NearTiles.Refresh(NearRing, chunkX, chunkZ);
        LawnTiles.Refresh(LawnRing, chunkX, chunkZ);
        FarTiles.Refresh(FarRing, chunkX, chunkZ);
    }

    private void ApplyGrassWind()
    {
        ApplyGroundCoverWind(NearTiles, NearRing.Size);
        ApplyGroundCoverWind(LawnTiles, LawnRing.Size);
    }

    private void ApplyGroundCoverWind(WorldCoverLayer<Node> tiles, int size)
    {
        var weather = Scene.Weather;
        foreach (var (tile, node) in tiles.Tiles)
        {
            if (node is not { Visible: true }) continue;
            var center = ToGraphics((tile.X + .5) * size, 0, (tile.Z + .5) * size);
            GraphicsGrassTile.SetWind(node, weather.Wind.Velocity(center, weather.Time));
        }
    }
}
