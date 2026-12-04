using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>One skeleton driven by an office avatar's pose. Geometry and textures come from a shared, verified GLB.</summary>
internal sealed partial class GraphicsCastSkin
{
    private readonly Node _visual;
    private readonly (Node Target, Node Driver, Matrix4x4 Basis)[] _bindings;
    private readonly (Node Node, Mesh Original)[] _meshes;
    private readonly int[] _colors;
    private readonly Node _actor, _head;
    private readonly Matrix4x4 _bindToHead;
    private Node? _glasses;
    private Node? _groom;
    private (string? Cut, int Color, GraphicsCastFiber Fiber) _groomKey;
    private readonly string _identity;
    internal bool StrandsVisible => _groom?.Visible == true;
    internal Vector3 HeadPosition => _head.WorldPosition;
    internal bool Glasses => _glasses?.Visible == true;
    internal string? Haircut => _style?.Haircut;
    internal GraphicsCastStyle? Appearance => _style;
    private GraphicsCastStyle? _style;

    private GraphicsCastSkin(Node actor, Node visual, (Node Target, Node Driver, Matrix4x4 Basis)[] bindings, int[] colors,
        Node head, Matrix4x4 bindToHead, string identity)
    {
        (_actor, _visual, _bindings, _colors) = (actor, visual, bindings, colors);
        (_head, _bindToHead, _identity) = (head, bindToHead, identity);
        _meshes = visual.Traverse().Where(node => node.Mesh is not null).Select(node => (node, node.Mesh!)).ToArray();
    }

    internal static GraphicsCastSkin? Attach(Scene template, GraphicsCharacterRig rig, int[] colors, string identity)
    {
        if (template.Skins.Count != 1 || template.Nodes.Count == 0) return null;
        var sourceSkin = template.Skins[0];
        var resolved = new Dictionary<Node, Node>();
        // The Innerscene GLB faces +Z; the Graphics actor faces -Z at zero heading.
        var visual = new Node("cast-skin")
        {
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI),
            Scale = new(1.75f / 1.6803f)
        };
        foreach (var source in template.Nodes) visual.AddChild(Copy(source));
        if (sourceSkin.Joints.Any(joint => !resolved.ContainsKey(joint))) return null;
        var skin = new Skin { InverseBindMatrices = sourceSkin.InverseBindMatrices };
        foreach (var joint in sourceSkin.Joints) skin.Joints.Add(resolved[joint]);
        foreach (var (old, node) in resolved)
            if (old.Skin == sourceSkin) node.Skin = skin;
        var drivers = rig.CastDrivers().ToDictionary(driver => driver.Bone, StringComparer.Ordinal);
        var bindings = new List<(Node, Node, Matrix4x4)>();
        // Traverse in parent-first order so each child sees the updated parent during retargeting.
        foreach (var joint in visual.Traverse())
        {
            if (joint.Name is null || !drivers.TryGetValue(joint.Name, out var driver) ||
                !Matrix4x4.Invert(driver.Neutral, out var inverseRest)) continue;
            bindings.Add((joint, driver.Driver, joint.WorldMatrix * driver.Correction * inverseRest));
        }
        var head = visual.Find("head");
        if (bindings.Count != drivers.Count || head is null ||
            !Matrix4x4.Invert(Relative(head, visual), out var bindToHead)) return null;

        var actor = rig.Root;
        foreach (var node in actor.Traverse())
            if (node.Mesh is not null) node.Visible = false;
        actor.AddChild(visual);
        return new GraphicsCastSkin(actor, visual, bindings.ToArray(), colors, head, bindToHead, identity);

        Node Copy(Node source)
        {
            var copy = new Node(source.Name) { Translation = source.Translation, Rotation = source.Rotation, Scale = source.Scale, Mesh = source.Mesh };
            resolved.Add(source, copy);
            foreach (var child in source.Children) copy.AddChild(Copy(child));
            return copy;
        }
    }

    internal void Update(GraphicsCastStyle style, double slide, float drop)
    {
        if (_style != style)
        {
            // Glasses and shaft diameter only affect their own meshes.
            if (_style is not { } previous ||
                (previous with { Glasses = style.Glasses, Fiber = previous.Fiber with { Diameter = style.Fiber.Diameter } }) != style)
            {
                _hairMaterials.Clear();
                foreach (var (node, original) in _meshes) node.Mesh = StyleMesh(original, style);
            }
            if (style.Glasses && _glasses is null)
            {
                _glasses = new Node("cast-eyewear") { Mesh = GraphicsCastEyewear.Mesh, LocalMatrix = _bindToHead };
                _head.AddChild(_glasses);
            }
            if (_glasses is not null) _glasses.Visible = style.Glasses;
            _style = style;
        }
        _visual.Translation = new(0, -drop, (float)-slide);
        foreach (var (target, driver, basis) in _bindings)
        {
            var parent = Relative(target.Parent, _actor);
            if (!Matrix4x4.Invert(parent, out var inverseParent)) continue;
            var local = basis * Relative(driver, _actor) * inverseParent;
            if (Matrix4x4.Decompose(local, out _, out var rotation, out _)) target.Rotation = Quaternion.Normalize(rotation);
        }
    }

    internal void SetStrandsVisible(bool visible)
    {
        if (visible && _style is { } style)
        {
            var key = (style.Haircut, style.HairColor ?? _colors[4], style.Fiber);
            if (_groomKey != key || _groom is null)
            {
                var scalp = _meshes.SelectMany(mesh => mesh.Original.Primitives).FirstOrDefault(p => p.Material?.Name == "avatar-skin");
                if (scalp is null) return;
                var mesh = GraphicsCastStrands.Build(scalp, _identity, key.Item1 == "bob", key.Item3, LinearRgb(key.Item2));
                if (mesh is null) return;
                if (_groom is null) _groom = _head.AddChild(new Node("cast-scalp-strands") { LocalMatrix = _bindToHead });
                _groom.Mesh = mesh;
                _groomKey = key;
            }
        }
        if (_groom is not null) _groom.Visible = visible;
    }

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
