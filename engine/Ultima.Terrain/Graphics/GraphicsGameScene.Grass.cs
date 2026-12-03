using System.Numerics;
using System.Runtime.InteropServices;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Decorative grass near the player: 8 m tiles of the engine's blade ribbons (TerrainGrassModel), streamed one per
    // frame and released behind, as the near ring of the Babylon.js game (game-grass.js). It starts with the engine's
    // constrained profile (compact ribbons); the renderer's wind bends the blades. The distant ring, the planted lawn,
    // the range fade and the footprints are not drawn yet.
    private const int GrassTile = 8;
    private const double WorldHalf = 400;
    private readonly Dictionary<(int X, int Z), Node?> _grass = [];
    private readonly Material _grassMaterial = new()
    {
        Name = "garden-grass", BaseColorFactor = new(.86f, .93f, .82f, 1), EmissiveFactor = new(.06f, .10f, .03f), MetallicFactor = 0,
        RoughnessFactor = .85f, DoubleSided = true, WindResponse = 1,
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
        _grass[tile] = samples.Length == 0 ? null : Scene.Add(new Node($"grass-tile:{tile.X}:{tile.Z}") { Mesh = GrassMesh(samples, tile) });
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

    // The engine's buffer: vertex and index counts (uint32), positions, normals, colours and roots (float32), then
    // uint16 indices. The ribbons are in engine space; mirroring Z for the renderer flips the winding.
    private Mesh GrassMesh(double[] samples, (int X, int Z) tile)
    {
        var bytes = TerrainGrassModel.Build(samples, TerrainGrassModel.Tier.Compact, null).AsSpan();
        var counts = MemoryMarshal.Cast<byte, uint>(bytes[..8]);
        int vertices = (int)counts[0], indexCount = (int)counts[1];
        var floats = MemoryMarshal.Cast<byte, float>(bytes.Slice(8, vertices * 13 * 4));
        var positions = new Vector3[vertices];
        var normals = new Vector3[vertices];
        var colors = new Vector4[vertices];
        for (var i = 0; i < vertices; i++)
        {
            positions[i] = new(floats[i * 3], floats[i * 3 + 1], -floats[i * 3 + 2]);
            var n = vertices * 3 + i * 3;
            normals[i] = new(floats[n], floats[n + 1], -floats[n + 2]);
            var c = vertices * 6 + i * 4;
            colors[i] = new(floats[c], floats[c + 1], floats[c + 2], floats[c + 3]);
        }
        var source = MemoryMarshal.Cast<byte, ushort>(bytes.Slice(8 + vertices * 13 * 4, indexCount * 2));
        var indices = new uint[indexCount];
        for (var i = 0; i + 2 < indexCount; i += 3) (indices[i], indices[i + 1], indices[i + 2]) = (source[i], source[i + 2], source[i + 1]);
        var mesh = new Mesh { Name = $"grass-tile:{tile.X}:{tile.Z}" };
        mesh.Primitives.Add(new MeshPrimitive { Positions = positions, Normals = normals, Colors = colors, Indices = indices, Material = _grassMaterial });
        return mesh;
    }
}
