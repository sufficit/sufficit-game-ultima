using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Effects;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Draws the drops breaking on plants while it rains, as createSplashes of game-canopy.js: a fixed pool of small V-shaped
/// lines. WorldRainSplashes decides them; playing moves nodes and never edits a mesh or a material.
/// </summary>
internal sealed class GraphicsRainSplashes
{
    private readonly WorldRainSplashes _splashes = new();
    private readonly Node[] _nodes = new Node[WorldRainSplashes.Capacity];

    internal GraphicsRainSplashes(Scene scene)
    {
        var mesh = new Mesh { Name = "rain-splash" };
        mesh.Primitives.Add(new MeshPrimitive
        {
            // The renderer's Z is the engine's mirrored.
            Positions = [Vector3.Zero, new(1, .8f, -.45f), Vector3.Zero, new(-1, .8f, -.45f)],
            Topology = PrimitiveTopology.Lines,
            Material = new Material
            {
                Name = mesh.Name, Unlit = true, DoubleSided = true,
                AlphaMode = AlphaMode.Blend, BaseColorFactor = new(.68f, .86f, 1, .68f),
            },
        });
        for (var i = 0; i < _nodes.Length; i++) _nodes[i] = scene.Add(new Node($"rain-splash-{i}") { Mesh = mesh, Visible = false });
    }

    /// <summary>Splashes in sight.</summary>
    internal int Visible => _splashes.Visible;

    /// <summary>Lets drops break on the foliage of a scattered plant; a mesh without foliage is ignored.</summary>
    internal void Register(Mesh prototype, GraphicsScatterSet set)
    {
        var probe = new Mesh();
        foreach (var primitive in prototype.Primitives)
            if (primitive.Material?.Name is "foliage" or "Leaves" or "bilberry_lod1")
                probe.Primitives.Add(new MeshPrimitive
                {
                    Positions = primitive.Positions, Indices = primitive.Indices, Material = new Material { DoubleSided = true },
                });
        if (probe.Primitives.Count == 0) return;
        var scene = new Scene();
        scene.Add(new Node("rain-probe") { Mesh = probe });
        var contacts = FoliageResponse.SampleRainContacts(scene, probe.Bounds, probe.Primitives.ToHashSet());
        var bounds = prototype.Bounds;
        _splashes.Register(set, contacts, bounds.Center, bounds.Size.Y);
    }

    /// <summary>Places the splashes of this moment; <paramref name="time"/> is in seconds.</summary>
    internal void Advance(double time, float rain, Vector3 eye)
    {
        _splashes.Advance(time, rain, eye);
        for (var i = 0; i < _nodes.Length; i++)
        {
            var node = _nodes[i];
            node.Visible = _splashes.IsShown(i);
            if (!node.Visible) continue;
            node.Translation = _splashes.Position(i);
            node.Scale = new(_splashes.Size(i));
        }
    }
}
