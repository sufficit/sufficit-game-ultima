using System.Numerics;
using System.Runtime.Versioning;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>One skeleton driven by an office avatar's pose. Geometry and textures come from a shared, verified GLB.</summary>
[SupportedOSPlatform("browser")]
internal sealed partial class GraphicsCastSkin
{
    private readonly Node _visual;
    private readonly (Node Target, Node Driver, Matrix4x4 Basis)[] _bindings;
    private readonly (Node Node, Mesh Original)[] _meshes;
    private readonly int[] _colors;
    // The skeleton by name: the poses look bones up every frame, and a tree walk would reserve memory each time.
    private readonly Dictionary<string, Node> _bones = new(StringComparer.Ordinal);
    private readonly Node _actor, _head;
    private readonly Matrix4x4 _bindToHead;
    private Node? _glasses;
    private readonly string _identity;
    /// <summary>The node that carries the skeleton under the actor, for the player's foot alignment.</summary>
    internal Node Visual => _visual;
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
        _fabrics = FabricNodes(_meshes);
        foreach (var node in visual.Traverse())
            if (node.Name is { } name) _bones.TryAdd(name, node);
    }

    // height and the drivers default to the office cast's; the player passes its own body height and anatomy drivers.
    internal static GraphicsCastSkin? Attach(Scene template, GraphicsCharacterRig rig, int[] colors, string identity,
        float height = 1.75f, IEnumerable<(string Bone, Node Driver, Matrix4x4 Neutral, Matrix4x4 Correction)>? skinDrivers = null)
    {
        if (template.Skins.Count != 1 || template.Nodes.Count == 0) return null;
        var sourceSkin = template.Skins[0];
        var resolved = new Dictionary<Node, Node>();
        // The Innerscene GLB faces +Z; the Graphics actor faces -Z at zero heading.
        var visual = new Node("cast-skin")
        {
            Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI),
            Scale = new(height / 1.6803f)
        };
        foreach (var source in template.Nodes) visual.AddChild(Copy(source));
        if (sourceSkin.Joints.Any(joint => !resolved.ContainsKey(joint))) return null;
        var skin = new Skin { InverseBindMatrices = sourceSkin.InverseBindMatrices };
        foreach (var joint in sourceSkin.Joints) skin.Joints.Add(resolved[joint]);
        foreach (var (old, node) in resolved)
            if (old.Skin == sourceSkin) node.Skin = skin;
        var drivers = (skinDrivers ?? rig.CastDrivers()).ToDictionary(driver => driver.Bone, StringComparer.Ordinal);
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

    // pose, when given, turns each retargeted joint's actor-space rotation (the player's authored poses).
    internal void Update(GraphicsCastStyle style, double slide, float drop, float sway = 0, Func<string, Quaternion, Quaternion>? pose = null)
    {
        if (_style != style)
        {
            // Glasses and shaft diameter only affect their own meshes.
            if (_style is not { } previous ||
                (previous with { Glasses = style.Glasses, Fiber = previous.Fiber with { Diameter = style.Fiber.Diameter } }) != style)
            {
                SetDetailedHair(false);
                _hairCards.Clear();
                _hairMaterials.Clear();
                foreach (var (node, original) in _meshes) node.Mesh = StyleMesh(original, style);
            }
            if (_style is { } current && current.Fiber.Diameter != style.Fiber.Diameter) SetDetailedHair(false);
            if (style.Glasses && _glasses is null)
            {
                _glasses = new Node("cast-eyewear") { Mesh = GraphicsCastEyewear.Mesh, LocalMatrix = _bindToHead };
                _head.AddChild(_glasses);
            }
            if (_glasses is not null) _glasses.Visible = style.Glasses;
            _style = style;
        }
        _visual.Translation = new(sway, -drop, (float)-slide);
        foreach (var (target, driver, basis) in _bindings)
        {
            var parent = Relative(target.Parent, _actor);
            if (!Matrix4x4.Invert(parent, out var inverseParent)) continue;
            var posed = basis * Relative(driver, _actor);
            if (pose is not null && target.Name is { } bone && Matrix4x4.Decompose(posed, out var size, out var turned, out var place))
                posed = Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromQuaternion(pose(bone, turned)) * Matrix4x4.CreateTranslation(place);
            var local = posed * inverseParent;
            if (Matrix4x4.Decompose(local, out _, out var rotation, out _)) target.Rotation = Quaternion.Normalize(rotation);
        }
    }

    /// <summary>The actor-space rotation of a bone by name, or null when the skeleton has no such bone.</summary>
    internal Quaternion? ActorRotation(string bone) =>
        _bones.TryGetValue(bone, out var node) && Matrix4x4.Decompose(Relative(node, _actor), out _, out var rotation, out _) ? rotation : null;

    /// <summary>Turns one bone's actor-space rotation in place, through its parent's current transform.</summary>
    internal void Turn(string bone, Func<string, Quaternion, Quaternion> change)
    {
        if (ActorRotation(bone) is { } rotation) Turn(bone, change(bone, rotation));
    }

    /// <summary>Gives one bone an actor-space rotation, through its parent's current transform.</summary>
    internal void Turn(string bone, Quaternion rotation)
    {
        if (!_bones.TryGetValue(bone, out var node) || !Matrix4x4.Decompose(Relative(node, _actor), out var size, out _, out var place) ||
            !Matrix4x4.Invert(Relative(node.Parent, _actor), out var inverseParent)) return;
        var posed = Matrix4x4.CreateScale(size) * Matrix4x4.CreateFromQuaternion(rotation) * Matrix4x4.CreateTranslation(place);
        if (Matrix4x4.Decompose(posed * inverseParent, out _, out var local, out _)) node.Rotation = Quaternion.Normalize(local);
    }

    /// <summary>
    /// Places the skeleton under the actor after <see cref="Update"/>: an offset and a pitch and yaw in the actor's
    /// engine space (z forward), as the engine's skin placement gives them for lying and falling poses.
    /// </summary>
    internal void Place(double x, double y, double z, double pitch, double yaw)
    {
        _visual.Translation = new((float)x, (float)y, (float)-z);
        var turned = Quaternion.CreateFromYawPitchRoll((float)yaw, (float)pitch, 0);
        // Mirrored on Z for the renderer, after the half turn that faces the Innerscene skeleton forward.
        _visual.Rotation = Quaternion.Concatenate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI), new(-turned.X, -turned.Y, turned.Z, turned.W));
    }

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
