using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Draws the dust kicked up by shoes on dry dirt: a fixed pool of soft quads that face the camera. The engine decides
/// where dust rises (WorldFootsteps), how it moves and fades (WorldStepDust) and what a puff looks like (WorldDustPuff).
/// As with the boot prints, a puff fades by showing another node with a fixed, fainter material, so playing never edits
/// a mesh or a material.
/// </summary>
internal sealed class GraphicsStepDust
{
    internal const int Capacity = WorldDustPuff.Capacity, Levels = WorldDustPuff.Levels;
    private readonly Node[] _nodes = new Node[Capacity * Levels];
    private readonly int[] _shown = new int[Capacity];
    private readonly Material[] _materials = new Material[Levels];
    private readonly WorldStepDust _puffs;

    // Built with the scene, so the first puff does not rebuild anything during play.
    internal GraphicsStepDust(Scene scene, Random? random = null)
    {
        _puffs = new(Capacity, Levels, random ?? Random.Shared);
        Array.Fill(_shown, -1);
        Build(scene);
    }

    /// <summary>
    /// Sets how opaque and how varied the next puffs are, as the Babylon.js game does. Only this call, which follows a
    /// player's choice, edits the shared materials; playing never does.
    /// </summary>
    internal void Configure(double intensity, double variation)
    {
        if (!_puffs.Configure(intensity, variation)) return;
        for (var level = 0; level < Levels; level++) _materials[level].BaseColorFactor = Shade(level);
    }

    private Vector4 Shade(int level) => new(WorldDustPuff.Colour, _puffs.Opacity(level));

    internal int Visible => _puffs.Visible;

    /// <summary>Starts the engine's particles: x, y, z and the velocity dx, dy, dz of each, in engine coordinates.</summary>
    internal void Kick(ReadOnlySpan<double> particles) => _puffs.Kick(particles);

    /// <summary>Moves, grows and fades the puffs; <paramref name="alpha"/> and <paramref name="beta"/> are the orbit camera's angles.</summary>
    internal void Advance(double delta, float alpha, float beta)
    {
        _puffs.Advance(delta);
        var facing = WorldDustPuff.Facing(alpha, beta);
        for (var i = 0; i < Capacity; i++)
        {
            var level = _puffs.Level(i);
            if (level >= 0)
            {
                var node = _nodes[i * Levels + level];
                var at = _puffs.Position(i);
                (node.Translation, node.Rotation, node.Scale) = (at with { Z = -at.Z }, facing, new Vector3(_puffs.Size(i)));
            }
            Show(i, level);
        }
    }

    /// <summary>Hides every puff at once.</summary>
    internal void Clear()
    {
        _puffs.Clear();
        for (var i = 0; i < Capacity; i++) Show(i, -1);
    }

    private void Show(int slot, int level)
    {
        if (level == _shown[slot]) return;
        if (_shown[slot] >= 0) _nodes[slot * Levels + _shown[slot]].Visible = false;
        if (level >= 0) _nodes[slot * Levels + level].Visible = true;
        _shown[slot] = level;
    }

    private void Build(Scene scene)
    {
        var texture = new Texture
        {
            Name = "step-dust",
            Image = Image.FromPixels(WorldDustPuff.Side, WorldDustPuff.Side, WorldDustPuff.Paint(), name: "step-dust"),
            Sampler = new Sampler { WrapS = TextureWrap.ClampToEdge, WrapT = TextureWrap.ClampToEdge },
        };
        for (var level = 0; level < Levels; level++)
        {
            var material = new Material
            {
                Name = "step-dust", BaseColorTexture = new TextureReference { Texture = texture },
                BaseColorFactor = Shade(level),
                MetallicFactor = 0, RoughnessFactor = 1, AlphaMode = AlphaMode.Blend,
            };
            _materials[level] = material;
            var mesh = Quad(material);
            for (var i = 0; i < Capacity; i++)
                _nodes[i * Levels + level] = scene.Add(new Node($"step-dust-{i}-{level}") { Mesh = mesh, Visible = false });
        }
    }

    // Lit from above like the ground, whatever way the quad turns.
    private static Mesh Quad(Material material)
    {
        var primitive = new MeshPrimitive
        {
            Positions = [new(-.5f, -.5f, 0), new(.5f, -.5f, 0), new(.5f, .5f, 0), new(-.5f, .5f, 0)],
            Normals = [Vector3.UnitY, Vector3.UnitY, Vector3.UnitY, Vector3.UnitY],
            Indices = [0, 1, 2, 0, 2, 3], Material = material,
        };
        primitive.TexCoords.Add([new(0, 1), new(1, 1), new(1, 0), new(0, 0)]);
        var mesh = new Mesh { Name = "step-dust" };
        mesh.Primitives.Add(primitive);
        return mesh;
    }
}
