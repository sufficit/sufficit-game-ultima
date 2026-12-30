using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Draws the shrubs that give way to a body (WorldShrubTouch). A touched copy is drawn by a small pool of posed copies
/// instead of its scatter, so the other shrubs keep their plain instanced draw. The pose is a grid of joints over the
/// shrub: each takes the displacement the Babylon.js vertex shader gave a branch at that point.
/// </summary>
internal sealed class GraphicsShrubContact
{
    internal const int Capacity = WorldShrubTouch.Capacity;

    private readonly GraphicsScatterSet _set;
    private readonly WorldShrubTouch _touch;
    private readonly Node _node;
    private readonly NodeInstances _copies = new(Capacity);
    private readonly InstancePoses _poses = new(Capacity, WorldShrubGrid.Count);
    // The copy each bent double stands for on screen, or -1.
    private readonly int[] _drawn = new int[Capacity];
    private readonly WorldShrubGrid _grid;

    internal GraphicsShrubContact(Scene scene, Mesh prototype, GraphicsScatterSet set)
    {
        _set = set;
        Array.Fill(_drawn, -1);
        var bounds = prototype.Bounds;
        _grid = new(bounds.Min, bounds.Max);
        _touch = new(set, (bounds.Max - bounds.Min) / 2, Capacity);
        var mesh = new Mesh { Name = prototype.Name + "-bent" };
        foreach (var primitive in prototype.Primitives) mesh.Primitives.Add(Bind(primitive));
        // Room for the largest displacement, so a bent copy is never culled while it shows.
        _poses.Bounds = new(bounds.Min - new Vector3(WorldShrubTouch.Room), bounds.Max + new Vector3(WorldShrubTouch.Room));
        var skin = new Skin();
        for (var i = 0; i < WorldShrubGrid.Count; i++) skin.Joints.Add(new Node());
        for (var i = 0; i < Capacity; i++) _copies.SetVisible(i, false);
        _copies.Poses = _poses;
        _node = scene.Add(new Node(mesh.Name) { Mesh = mesh, Skin = skin, Instances = _copies, Visible = false });
    }

    /// <summary>Shrubs drawn bent.</summary>
    internal int Bent => _touch.Bent;

    /// <summary>Whether this node draws the bent shrubs.</summary>
    internal bool Draws(Node node) => ReferenceEquals(node, _node);

    /// <summary>The scattered copy that a bent instance stands for, or -1.</summary>
    internal int CopyAt(int slot) => _touch.CopyAt(slot);

    /// <summary>Advances the contacts (WorldShrubTouch.Advance) and poses the bent shrubs.</summary>
    internal void Advance(double delta, ReadOnlySpan<double> actors, Func<int, bool> held)
    {
        _touch.Advance(delta, actors, held);
        Draw();
    }

    /// <summary>Stands every bent shrub up at once.</summary>
    internal void Clear()
    {
        _touch.Clear();
        Draw();
    }

    private void Draw()
    {
        for (var slot = 0; slot < Capacity; slot++)
        {
            var copy = _touch.CopyAt(slot);
            if (_drawn[slot] != copy)
            {
                if (_drawn[slot] >= 0) _set.Bend(_drawn[slot], false);
                if (copy >= 0) _set.Bend(copy, true);
                _drawn[slot] = copy;
                _copies.SetVisible(slot, copy >= 0);
            }
            if (copy >= 0) Pose(slot, copy);
        }
        _node.Visible = _touch.Bent > 0;
    }

    private void Pose(int slot, int index)
    {
        var source = _set.Current;
        if (_copies.Translation(slot) != source.Translation(index) || _copies.Rotation(slot) != source.Rotation(index) ||
            _copies.Scale(slot) != source.Scale(index))
            _copies.Set(slot, source.Translation(index), source.Rotation(index), source.Scale(index));
        var press = _touch.Press(slot);
        var palette = _poses.Palette(slot);
        for (var point = 0; point < WorldShrubGrid.Root; point++)
        {
            var (x, z) = _grid.At(point);
            palette[point] = Displace(x, z, press);
        }
    }

    private static Matrix4x4 Displace(float anchorX, float anchorZ, (float X, float Z, float Pressure, float Phase) press)
    {
        var (x, z, height) = WorldShrubTouch.Branch(anchorX, anchorZ, press);
        var matrix = Matrix4x4.CreateScale(1, height, 1);
        matrix.Translation = new(x, 0, z);
        return matrix;
    }

    // Every vertex follows the grid from its stem attachment (WorldShrubGrid.Follow), so a leaf moves whole.
    private MeshPrimitive Bind(MeshPrimitive source)
    {
        var positions = source.Positions;
        var points = new double[positions.Length * 3];
        for (var i = 0; i < positions.Length; i++)
            (points[i * 3], points[i * 3 + 1], points[i * 3 + 2]) = (positions[i].X, positions[i].Y, positions[i].Z);
        double[] uvs = source.TexCoords.Count > 0 ? [.. source.TexCoords[0].SelectMany(uv => new double[] { uv.X, uv.Y })] : [];
        int[] triangles = source.Indices is { } indices ? Array.ConvertAll(indices, i => (int)i) : [.. Enumerable.Range(0, positions.Length)];
        var anchors = WorldShrubContact.LeafAnchors(points, uvs, triangles);
        var joints = new JointIndices[positions.Length];
        var weights = new Vector4[positions.Length];
        for (var i = 0; i < positions.Length; i++)
        {
            var (a, b, c, shares) = _grid.Follow(new(anchors[i * 3], anchors[i * 3 + 1], anchors[i * 3 + 2]));
            joints[i] = new((ushort)a, (ushort)b, (ushort)c, WorldShrubGrid.Root);
            weights[i] = shares;
        }
        var bound = new MeshPrimitive
        {
            Topology = source.Topology, Positions = positions, Normals = source.Normals, Tangents = source.Tangents,
            Colors = source.Colors, Indices = source.Indices, Material = source.Material, Joints = joints, Weights = weights,
        };
        bound.TexCoords.AddRange(source.TexCoords);
        return bound;
    }
}
