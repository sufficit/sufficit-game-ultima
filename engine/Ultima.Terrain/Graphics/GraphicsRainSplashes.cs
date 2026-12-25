using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Effects;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Drops breaking on the plants nearest to the camera while it rains, as createSplashes of game-canopy.js: a fixed pool
/// of small V-shaped lines at points a vertical drop reaches. Playing moves nodes and never edits a mesh or a material.
/// </summary>
internal sealed class GraphicsRainSplashes
{
    internal const int Plants = 4, PerPlant = 4, Capacity = Plants * PerPlant;
    internal const float Threshold = .12f, Reach = 14;
    private const double ScanInterval = .25, Rate = 1.23;
    private readonly List<(GraphicsScatterSet Set, Vector3[] Contacts, Vector3 Center, float Height)> _plants = [];
    private readonly List<(int Plant, int Copy, float Distance)> _near = [];
    private readonly Node[] _nodes = new Node[Capacity];
    private double _scanned = double.NegativeInfinity;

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
        for (var i = 0; i < Capacity; i++) _nodes[i] = scene.Add(new Node($"rain-splash-{i}") { Mesh = mesh, Visible = false });
    }

    /// <summary>Splashes in sight.</summary>
    internal int Visible => _nodes.Count(node => node.Visible);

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
        if (contacts.Length > 0) _plants.Add((set, contacts, bounds.Center, bounds.Size.Y));
    }

    /// <summary>Places the splashes of this moment; <paramref name="time"/> is in seconds.</summary>
    internal void Advance(double time, float rain, Vector3 eye)
    {
        if (rain <= Threshold)
        {
            Clear();
            return;
        }
        if (time - _scanned >= ScanInterval || time < _scanned) Scan(time, eye);
        var beat = time * Rate;
        for (var i = 0; i < Capacity; i++)
        {
            var node = _nodes[i];
            var phase = (float)((beat + i * .618034) % 1);
            var slot = i / PerPlant;
            if (slot >= _near.Count || phase > .12f + rain * .11f || !_plants[_near[slot].Plant].Set.IsShown(_near[slot].Copy))
            {
                node.Visible = false;
                continue;
            }
            var (set, contacts, _, height) = _plants[_near[slot].Plant];
            var copy = _near[slot].Copy;
            var contact = contacts[(int)((i * 11 + (long)beat) % contacts.Length)];
            node.Translation = Vector3.Transform(contact, set.Current.Matrix(copy));
            node.Scale = new(Math.Max(.035f, height * set.Current.Scale(copy).Y * (.014f + phase * .065f)));
            node.Visible = true;
        }
    }

    internal void Clear()
    {
        foreach (var node in _nodes) node.Visible = false;
    }

    // The nearest plants, looked up four times a second.
    private void Scan(double time, Vector3 eye)
    {
        _scanned = time;
        _near.Clear();
        for (var p = 0; p < _plants.Count; p++)
        {
            var (set, _, center, _) = _plants[p];
            for (var i = 0; i < set.Current.Count; i++)
            {
                if (!set.IsShown(i)) continue;
                var distance = Vector3.DistanceSquared(eye, Vector3.Transform(center * set.Current.Scale(i), set.Current.Rotation(i)) + set.Current.Translation(i));
                if (distance >= Reach * Reach) continue;
                var at = _near.Count;
                while (at > 0 && _near[at - 1].Distance > distance) at--;
                if (at == Plants) continue;
                _near.Insert(at, (p, i, distance));
                if (_near.Count > Plants) _near.RemoveAt(Plants);
            }
        }
    }
}
