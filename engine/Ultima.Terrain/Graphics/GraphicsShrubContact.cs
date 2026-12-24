using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// Shrubs that give way to a body (WorldShrubContact). A touched copy is drawn by a small pool of posed copies instead of
/// its scatter, so the other shrubs keep their plain instanced draw. The pose is a grid of joints over the shrub: each
/// takes the displacement the Babylon.js vertex shader gave a branch at that point.
/// </summary>
internal sealed class GraphicsShrubContact
{
    internal const int Capacity = 6;
    private const int Side = 5, Root = Side * Side, JointCount = Root + 1;
    private const float Reach = 3;

    private readonly GraphicsScatterSet _set;
    private readonly WorldShrubContact _contact = new();
    private readonly Node _node;
    private readonly NodeInstances _copies = new(Capacity);
    private readonly InstancePoses _poses = new(Capacity, JointCount);
    private readonly int[] _slots = new int[Capacity];
    private readonly Vector3 _min, _cell, _half;
    private readonly List<int> _near = [];
    private readonly List<double> _values = [];

    internal GraphicsShrubContact(Scene scene, Mesh prototype, GraphicsScatterSet set)
    {
        _set = set;
        Array.Fill(_slots, -1);
        var bounds = prototype.Bounds;
        _min = bounds.Min;
        _half = (bounds.Max - bounds.Min) / 2;
        _cell = Vector3.Max((bounds.Max - bounds.Min) / (Side - 1), new(1e-4f));
        var mesh = new Mesh { Name = prototype.Name + "-bent" };
        foreach (var primitive in prototype.Primitives) mesh.Primitives.Add(Bind(primitive));
        // Room for the largest displacement, so a bent copy is never culled while it shows.
        _poses.Bounds = new(bounds.Min - new Vector3(.3f), bounds.Max + new Vector3(.3f));
        var skin = new Skin();
        for (var i = 0; i < JointCount; i++) skin.Joints.Add(new Node());
        for (var i = 0; i < Capacity; i++) _copies.SetVisible(i, false);
        _copies.Poses = _poses;
        _node = scene.Add(new Node(mesh.Name) { Mesh = mesh, Skin = skin, Instances = _copies, Visible = false });
    }

    /// <summary>Shrubs drawn bent.</summary>
    internal int Bent => _slots.Count(index => index >= 0);

    /// <summary>Whether this node draws the bent shrubs.</summary>
    internal bool Draws(Node node) => ReferenceEquals(node, _node);

    /// <summary>The scattered copy that a bent instance stands for, or -1.</summary>
    internal int CopyAt(int slot) => slot >= 0 && slot < Capacity ? _slots[slot] : -1;

    /// <summary>
    /// Advances the contacts by <paramref name="delta"/> seconds. <paramref name="actors"/> are renderer positions
    /// [x, y, z] of the bodies; <paramref name="held"/> tells whether a copy is being carried.
    /// </summary>
    internal void Advance(double delta, ReadOnlySpan<double> actors, Func<int, bool> held)
    {
        _near.Clear();
        _values.Clear();
        var copies = _set.Current;
        for (var i = 0; i < copies.Count; i++)
        {
            var slot = Array.IndexOf(_slots, i);
            if (!_set.IsShown(i) || held(i))
            {
                if (slot >= 0) Release(slot);
                continue;
            }
            var place = copies.Translation(i);
            if (slot < 0 && !IsNear(actors, place)) continue;
            var rotation = copies.Rotation(i);
            var scale = copies.Scale(i);
            _near.Add(i);
            // The rule's yaw turns like the renderer's: both map local x to (cos, -sin) on the ground.
            _values.AddRange([i, place.X, place.Y, place.Z, 2 * Math.Atan2(rotation.Y, rotation.W), scale.X, scale.Y, scale.Z]);
        }
        if (_near.Count > 0)
        {
            var states = _contact.Update(actors, _values.ToArray(), _half.X, _half.Y, _half.Z, delta);
            for (var s = 0; s + WorldShrubContact.OutputStride <= states.Length; s += WorldShrubContact.OutputStride)
                Show(_near[(int)states[s]], (float)states[s + 1], (float)states[s + 2], (float)states[s + 3], (float)states[s + 4]);
        }
        _node.Visible = Bent > 0;
    }

    /// <summary>Stands every bent shrub up at once.</summary>
    internal void Clear()
    {
        for (var slot = 0; slot < Capacity; slot++) if (_slots[slot] >= 0) Release(slot);
        _node.Visible = false;
    }

    private static bool IsNear(ReadOnlySpan<double> actors, Vector3 place)
    {
        for (var a = 0; a + 2 < actors.Length; a += 3)
            if (Math.Abs(actors[a] - place.X) < Reach && Math.Abs(actors[a + 2] - place.Z) < Reach) return true;
        return false;
    }

    private void Show(int index, float x, float z, float pressure, float phase)
    {
        var slot = Array.IndexOf(_slots, index);
        if (pressure <= 0)
        {
            if (slot >= 0) Release(slot);
            return;
        }
        if (slot < 0)
        {
            slot = Array.IndexOf(_slots, -1);
            if (slot < 0) return;
            _slots[slot] = index;
            _set.Bend(index, true);
            _copies.SetVisible(slot, true);
        }
        var source = _set.Current;
        if (_copies.Translation(slot) != source.Translation(index) || _copies.Rotation(slot) != source.Rotation(index) ||
            _copies.Scale(slot) != source.Scale(index))
            _copies.Set(slot, source.Translation(index), source.Rotation(index), source.Scale(index));
        var palette = _poses.Palette(slot);
        for (var row = 0; row < Side; row++)
        for (var column = 0; column < Side; column++)
            palette[row * Side + column] = Displace(_min.X + column * _cell.X, _min.Z + row * _cell.Z, x, z, pressure, phase);
    }

    private void Release(int slot)
    {
        _set.Bend(_slots[slot], false);
        _slots[slot] = -1;
        _copies.SetVisible(slot, false);
    }

    // The branch displacement of game-shrub-contact.js at one point; the vertex weights carry the flex by height.
    private static Matrix4x4 Displace(float anchorX, float anchorZ, float x, float z, float pressure, float phase)
    {
        var away = new Vector2(anchorX - x, anchorZ - z);
        var distance = away.Length();
        var touch = pressure * (1 - Smooth(.12f, .57f, distance));
        if (touch <= 0) return Matrix4x4.Identity;
        var angle = MathF.Atan2(anchorZ, anchorX + .0001f);
        var crush = Smooth(.10f, .76f, MathF.Sin(angle * 5 + phase));
        var direction = away + (1 - Smooth(0, .12f, distance)) * .08f * new Vector2(MathF.Cos(angle), MathF.Sin(angle));
        var spread = direction / MathF.Max(direction.Length(), .06f) * touch * (.20f + .065f * crush);
        var matrix = Matrix4x4.CreateScale(1, 1 - touch * (.045f + .20f * crush), 1);
        matrix.Translation = new(spread.X, 0, spread.Y);
        return matrix;
    }

    private static float Smooth(float from, float to, float value)
    {
        var t = Math.Clamp((value - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    // Every vertex follows the three grid joints around its stem attachment, so a leaf moves whole; what the stem's
    // height does not flex stays with the root joint.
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
            var u = Math.Clamp((anchors[i * 3] - _min.X) / _cell.X, 0, Side - 1);
            var v = Math.Clamp((anchors[i * 3 + 2] - _min.Z) / _cell.Z, 0, Side - 1);
            int column = Math.Min((int)u, Side - 2), row = Math.Min((int)v, Side - 2);
            (u, v) = (u - column, v - row);
            var corner = row * Side + column;
            var flex = Smooth(.025f, .30f, anchors[i * 3 + 1]);
            // The cell's two triangles share the diagonal, so neighbouring stems stay joined.
            var lower = u >= v;
            joints[i] = new((ushort)corner, (ushort)(lower ? corner + 1 : corner + Side), (ushort)(corner + Side + 1), Root);
            weights[i] = new Vector4(1 - MathF.Max(u, v), MathF.Abs(u - v), MathF.Min(u, v), 0) * flex + new Vector4(0, 0, 0, 1 - flex);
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
