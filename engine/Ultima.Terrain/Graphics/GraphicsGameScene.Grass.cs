using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Decorative grass near the player: 8 m tiles of the engine's blade ribbons (TerrainGrassModel), streamed one per
    // frame and released behind, as the near ring of the Babylon.js game (game-grass.js). It starts with the engine's
    // constrained profile (compact ribbons); wind bends each blade above its own root. The distant ring, the planted lawn,
    // the range fade and the footprints are not drawn yet.
    private const int GrassTile = 8;
    private const double WorldHalf = 400;
    private readonly Dictionary<(int X, int Z), Node?> _grass = [];
    private readonly Material _grassMaterial = new()
    {
        Name = "garden-grass", BaseColorFactor = new(.86f, .93f, .82f, 1), EmissiveFactor = new(.06f, .10f, .03f), MetallicFactor = 0,
        RoughnessFactor = .85f, DoubleSided = true,
    };
    private double[]? _grassQuality;
    private int _grassDensity = 50, _grassNear = 100;

    private double[] GrassQuality => _grassQuality ??= BrowserExports.GrassQuality(
        Humanoid.ResolveBody(null).Species, "dense", true, "", _grassDensity, _grassNear, 100);

    private void ApplyGrassOptions(int density, int near)
    {
        if (_grassDensity == density && _grassNear == near) return;
        if (_grassDensity != density)
        {
            // Existing tiles contain the previous density's vertex buffers. Stream their replacements normally.
            foreach (var node in _grass.Values)
                if (node is not null) Scene.Nodes.Remove(node);
            _grass.Clear();
        }
        (_grassDensity, _grassNear, _grassQuality) = (density, near, null);
    }

    /// <summary>Grass tiles drawn, for the measurement probe.</summary>
    internal int GrassCount => _grass.Values.Count(node => node is not null);

    // Each frame: releases the tiles left behind and builds the nearest missing one.
    private void StreamGrass()
    {
        var quality = GrassQuality;
        var range = quality[0];
        var reach = range + GrassTile;
        (int X, int Z)? next = null;
        var nearest = double.MaxValue;
        for (var z = (int)Math.Floor((_z - reach) / GrassTile); z <= (int)Math.Floor((_z + reach) / GrassTile); z++)
        {
            for (var x = (int)Math.Floor((_x - reach) / GrassTile); x <= (int)Math.Floor((_x + reach) / GrassTile); x++)
            {
                var distance = double.Hypot((x + .5) * GrassTile - _x, (z + .5) * GrassTile - _z);
                if (distance > reach || distance >= nearest || _grass.ContainsKey((x, z))) continue;
                (next, nearest) = ((x, z), distance);
            }
        }
        foreach (var (key, node) in _grass.ToArray())
        {
            if (double.Hypot((key.X + .5) * GrassTile - _x, (key.Z + .5) * GrassTile - _z) <= reach + 6) continue;
            if (node is not null) Scene.Nodes.Remove(node);
            _grass.Remove(key);
        }
        if (next is not { } tile) return;
        var samples = BrowserExports.BuildGrassTile(tile.X, tile.Z, (int)quality[2], WorldHalf, GrassTile);
        var name = $"grass-tile:{tile.X}:{tile.Z}";
        _grass[tile] = samples.Length == 0 ? null : Scene.Add(new Node(name)
        {
            Mesh = GraphicsGrassTile.Build(name, samples, _grassMaterial, GrassGround)
        });
    }

    // Drops the tiles a surface edit touches (x, z, radius, geometry flag per brush); the stream rebuilds them.
    private void InvalidateGrass(double[] brushes)
    {
        foreach (var (key, node) in _grass.ToArray())
        {
            for (var i = 0; i + 3 < brushes.Length; i += 4)
            {
                if (double.Hypot((key.X + .5) * GrassTile - brushes[i], (key.Z + .5) * GrassTile - brushes[i + 1]) > brushes[i + 2] + GrassTile) continue;
                if (node is not null) Scene.Nodes.Remove(node);
                _grass.Remove(key);
                break;
            }
        }
    }

    private static double GrassGround(double x, double z) => BrowserExports.VisibleGroundHeight(x, z, true, double.NaN);

    // The outer row covers blades whose roots cross the chunk edge from a neighbouring tile.
    private void RefreshGrassForChunk(int chunkX, int chunkZ)
    {
        if (_grass.Count == 0) return;
        const int tilesPerChunk = TerrainSurface.Chunk / GrassTile;
        var firstX = chunkX * tilesPerChunk - tilesPerChunk / 2;
        var firstZ = chunkZ * tilesPerChunk - tilesPerChunk / 2;
        for (var z = firstZ - 1; z <= firstZ + tilesPerChunk; z++)
        for (var x = firstX - 1; x <= firstX + tilesPerChunk; x++)
            if (_grass.Remove((x, z), out var node) && node is not null) Scene.Nodes.Remove(node);
    }

    private void ApplyGrassWind()
    {
        var weather = Scene.Weather;
        foreach (var (tile, node) in _grass)
        {
            if (node?.Mesh is not { } mesh) continue;
            var center = ToGraphics((tile.X + .5) * GrassTile, 0, (tile.Z + .5) * GrassTile);
            GraphicsGrassTile.SetWind(mesh, weather.Wind.Velocity(center, weather.Time));
        }
    }
}
