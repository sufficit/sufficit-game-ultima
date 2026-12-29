using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Painted water: one translucent disc per water brush, 12 cm above the ground, with the engine's ripple normal
    // map repeating every three metres, as the Babylon.js game draws it (game-water.js). The current of the
    // ground's slope scrolls the ripples.
    // A water paint with its own height above the ground (dh), as in an excavated pond, uses that instead.
    private const double WaterLift = .12, WaterPeriod = 3;
    private const int WaterSides = 24, WaterTextureSize = 128;
    private readonly Dictionary<string, Node> _water = new(StringComparer.Ordinal);
    private readonly Dictionary<Node, WorldEditOp> _waterOps = [];
    private readonly Dictionary<Node, (double East, double North)> _waterCurrents = [];
    private Texture? _ripples;

    /// <summary>Water surfaces drawn, for the measurement probe.</summary>
    internal int WaterCount => _water.Count;

    // Follows the journal's water paints: new brushes gain a disc, removed or collected ones lose it, and all follow the ground.
    private void SyncWater()
    {
        var remaining = new HashSet<string>(_water.Keys, StringComparer.Ordinal);
        foreach (var op in _world.Ground.Edits.Water(_garden.Scatters.Collected))
        {
            var (x, z, radius) = (op.X, op.Z, op.R);
            if (!double.IsFinite(x + z + radius) || radius <= 0) continue;
            var id = op.ResourceId("water");
            remaining.Remove(id);
            if (!_water.TryGetValue(id, out var node)) node = _water[id] = Scene.Add(WaterDisc(id, (float)radius));
            node.Translation = ToGraphics(x, GroundHeight(x, z) + (double.IsFinite(op.Dh) ? op.Dh : WaterLift), z);
            _waterOps[node] = op;
            var current = WorldWaterFlow.At(_world.Ground.Surface, x, z, radius);
            if (current == (0, 0)) _waterCurrents.Remove(node);
            else _waterCurrents[node] = current;
        }
        foreach (var id in remaining)
        {
            _waterOps.Remove(_water[id]);
            _waterCurrents.Remove(_water[id]);
            Scene.Nodes.Remove(_water[id]);
            _water.Remove(id);
        }
    }

    // Still water is not in the list, so it uploads nothing. The offset moves the sampling window against the visible flow.
    private void AdvanceWater(double delta)
    {
        foreach (var (node, current) in _waterCurrents)
        {
            if (!node.Visible || node.Mesh?.Primitives[0].Material?.NormalTexture is not { Transform: { } transform } ripples) continue;
            var offset = new Vector2(
                (float)((transform.Offset.X - current.East * delta / WaterPeriod) % 1),
                (float)((transform.Offset.Y - current.North * delta / WaterPeriod) % 1));
            ripples.Transform = transform with { Offset = offset };
        }
    }

    private Node WaterDisc(string id, float radius)
    {
        _ripples ??= new Texture
        {
            Name = "water-ripples",
            Image = Image.FromPixels(WaterTextureSize, WaterTextureSize, TerrainSceneryTextures.Water(WaterTextureSize), name: "water-ripples"),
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
        var mesh = new Mesh { Name = id };
        mesh.Primitives.Add(primitive);
        return new Node(id) { Mesh = mesh };
    }
}
