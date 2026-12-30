using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Painted water: one translucent disc per water of the engine (WorldWaters), with the engine's ripple normal
    // map repeating every three metres, as the Babylon.js game draws it (game-water.js). The current of the
    // ground's slope scrolls the ripples.
    private readonly Dictionary<string, Node> _water = new(StringComparer.Ordinal);
    private readonly Dictionary<Node, WorldWater> _waterNodes = [];
    private readonly WorldWaters _waters = new();
    private Texture? _ripples;

    /// <summary>Water surfaces drawn, for the measurement probe.</summary>
    internal int WaterCount => _water.Count;

    // Draws the engine's waters: a new one gains a disc, one that left loses it, and all follow the ground.
    private void SyncWater()
    {
        _waters.Sync(_world.Ground.Edits.Water(_garden.Scatters.Collected), _world.Ground.Surface, GroundHeight);
        foreach (var (id, node) in _water)
        {
            if (_waters.All.ContainsKey(id)) continue;
            _waterNodes.Remove(node);
            Scene.Nodes.Remove(node);
            // Removing entries keeps a dictionary's enumeration valid.
            _water.Remove(id);
        }
        foreach (var (id, water) in _waters.All)
        {
            if (!_water.TryGetValue(id, out var node)) node = _water[id] = Scene.Add(WaterDisc(id, (float)water.Op.R, (float)water.RippleRepeat));
            node.Translation = ToGraphics(water.Op.X, water.Level, water.Op.Z);
            _waterNodes[node] = water;
        }
    }

    // Still water uploads nothing. The engine drifts the ripples of the rest (WorldWater.Drift).
    private void AdvanceWater(double delta)
    {
        foreach (var (node, water) in _waterNodes)
        {
            if (water.Still || !node.Visible ||
                node.Mesh?.Primitives[0].Material?.NormalTexture is not { Transform: { } transform } ripples) continue;
            var (east, north) = water.Drift(transform.Offset.X, transform.Offset.Y, delta);
            ripples.Transform = transform with { Offset = new((float)east, (float)north) };
        }
    }

    private Node WaterDisc(string id, float radius, float repeat)
    {
        _ripples ??= new Texture
        {
            Name = "water-ripples",
            Image = Image.FromPixels(WorldWaterShape.RippleSize, WorldWaterShape.RippleSize,
                TerrainSceneryTextures.Water(WorldWaterShape.RippleSize), name: "water-ripples"),
        };
        var look = WorldWaterLook.Painted;
        var material = new Material
        {
            Name = "water", BaseColorFactor = new(look.Colour, look.Opacity), EmissiveFactor = look.Glow, MetallicFactor = 0,
            RoughnessFactor = look.Roughness, AlphaMode = AlphaMode.Blend,
            NormalTexture = new TextureReference { Texture = _ripples, Transform = new TextureTransform(Vector2.Zero, 0, new Vector2(repeat, repeat)) },
        };
        const int sides = WorldWaterShape.Sides;
        var positions = new Vector3[sides + 1];
        var normals = new Vector3[sides + 1];
        var uvs = new Vector2[sides + 1];
        var indices = new uint[sides * 3];
        (normals[0], uvs[0]) = (Vector3.UnitY, WorldWaterShape.CentreRipple);
        for (var i = 0; i < sides; i++)
        {
            (positions[i + 1], uvs[i + 1]) = WorldWaterShape.RimPoint(i, radius);
            normals[i + 1] = Vector3.UnitY;
            // Counter-clockwise seen from above.
            (indices[i * 3], indices[i * 3 + 1], indices[i * 3 + 2]) = (0, (uint)((i + 1) % sides + 1), (uint)(i + 1));
        }
        var primitive = new MeshPrimitive { Positions = positions, Normals = normals, Indices = indices, Material = material };
        primitive.TexCoords.Add(uvs);
        var mesh = new Mesh { Name = id };
        mesh.Primitives.Add(primitive);
        return new Node(id) { Mesh = mesh };
    }
}
