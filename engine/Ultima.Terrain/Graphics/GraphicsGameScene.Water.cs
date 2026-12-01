using System.Numerics;
using System.Text.Json;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Painted water: one translucent disc per water brush, 12 cm above the ground, with the engine's ripple normal
    // map repeating every three metres, as the Babylon.js game draws it (game-water.js). The current does not scroll
    // the ripples yet.
    private const double WaterLift = .12, WaterPeriod = 3;
    private const int WaterSides = 24, WaterTextureSize = 128;
    private readonly Dictionary<string, Node> _water = new(StringComparer.Ordinal);
    private Texture? _ripples;

    /// <summary>Water surfaces drawn, for the measurement probe.</summary>
    internal int WaterCount => _water.Count;

    // Follows the journal's water paints: new brushes gain a disc, removed ones lose it, and all follow the ground.
    private void SyncWater()
    {
        using var document = JsonDocument.Parse(BrowserExports.WorldWaterPaints());
        var remaining = new HashSet<string>(_water.Keys, StringComparer.Ordinal);
        foreach (var op in document.RootElement.EnumerateArray())
        {
            double x = Number(op, "x"), z = Number(op, "z"), radius = Number(op, "r");
            if (!double.IsFinite(x + z + radius) || radius <= 0) continue;
            var id = FormattableString.Invariant($"{x:0.###}|{z:0.###}|{radius:0.###}");
            remaining.Remove(id);
            if (!_water.TryGetValue(id, out var node)) node = _water[id] = Scene.Add(WaterDisc(id, (float)radius));
            node.Translation = ToGraphics(x, BrowserExports.Height(x, z) + WaterLift, z);
        }
        foreach (var id in remaining)
        {
            Scene.Nodes.Remove(_water[id]);
            _water.Remove(id);
        }
    }

    private Node WaterDisc(string id, float radius)
    {
        _ripples ??= new Texture
        {
            Name = "water-ripples",
            Image = new Image { Name = "water-ripples", MimeType = "image/png", Data = TerrainPng.Encode(TerrainSceneryTextures.Water(WaterTextureSize), WaterTextureSize, WaterTextureSize) },
        };
        var repeat = (float)(2 * radius / WaterPeriod);
        var material = new Material
        {
            Name = "water", BaseColorFactor = new(.10f, .34f, .55f, .74f), EmissiveFactor = new(.02f, .05f, .08f), MetallicFactor = 0,
            RoughnessFactor = .12f, AlphaMode = AlphaMode.Blend,
            NormalTexture = new TextureReference { Texture = _ripples, Transform = new TextureTransform(Vector2.Zero, 0, new Vector2(repeat, repeat)) },
        };
        var positions = new Vector3[WaterSides + 1];
        var normals = new Vector3[WaterSides + 1];
        var uvs = new Vector2[WaterSides + 1];
        var indices = new uint[WaterSides * 3];
        (normals[0], uvs[0]) = (Vector3.UnitY, new(.5f, .5f));
        for (var i = 0; i < WaterSides; i++)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / WaterSides);
            positions[i + 1] = new(cos * radius, 0, sin * radius);
            normals[i + 1] = Vector3.UnitY;
            // U follows east and V north, so the ripples keep their world direction on every brush.
            uvs[i + 1] = new(.5f + cos / 2, .5f - sin / 2);
            // Counter-clockwise seen from above.
            (indices[i * 3], indices[i * 3 + 1], indices[i * 3 + 2]) = (0, (uint)((i + 1) % WaterSides + 1), (uint)(i + 1));
        }
        var primitive = new MeshPrimitive { Positions = positions, Normals = normals, Indices = indices, Material = material };
        primitive.TexCoords.Add(uvs);
        var mesh = new Mesh { Name = "water-" + id };
        mesh.Primitives.Add(primitive);
        return new Node("water-" + id) { Mesh = mesh };
    }
}
