using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The scarf some outfits wear (character-appearance.js): a flattened roll around the neck that follows the chest
/// bone, and a short folded end that hangs from the chest in gravity space and swings with the engine's scarf angle
/// (PlayerOutfit). Both share the shirt's colour, lightened to stand apart.
/// </summary>
internal sealed class GraphicsPlayerScarf
{
    private readonly Node _actor, _visual, _anchor, _hinge;

    private GraphicsPlayerScarf(Node actor, Node visual, Node anchor, Node hinge) => (_actor, _visual, _anchor, _hinge) = (actor, visual, anchor, hinge);

    /// <summary>Wraps the scarf while the skin is still in its bind pose; null without a chest bone.</summary>
    internal static GraphicsPlayerScarf? Wear(Node actor, Node visual, int shirt)
    {
        if (visual.Find("spine_03") is not { } chest) return null;
        var colour = Vector3.Lerp(Linear(shirt), Vector3.One, .22f);
        var material = new Material { Name = "outfit-scarf-color", BaseColorFactor = new(colour, 1), MetallicFactor = 0, RoughnessFactor = .85f };
        // Positions are in the avatar file's space (metres, face toward +Z), as the Babylon.js game sets them.
        var collar = MeshBuilder.ToMesh("outfit-scarf-collar", GraphicsShapes.Torus(.15f, .062f, 20, material));
        Adopt(chest, visual, new Node("outfit-scarf-collar") { Mesh = collar }, Matrix4x4.CreateScale(1, .72f, 1.12f) * Matrix4x4.CreateTranslation(0, 1.418f, .012f));
        var anchor = Adopt(chest, visual, new Node("outfit-scarf-anchor"), Matrix4x4.CreateTranslation(-.03f, 1.40f, -.088f));
        var hinge = actor.AddChild(new Node("outfit-scarf-hinge"));
        // A short folded end, thick enough to read as cloth from the side rather than as a strap.
        var tail = MeshBuilder.ToMesh("outfit-scarf-tail", MeshBuilder.Box(new Vector3(.07f, .20f, .022f), material));
        hinge.AddChild(new Node("outfit-scarf-tail") { Mesh = tail, Translation = new(0, -.10f, 0) });
        return new(actor, visual, anchor, hinge);
    }

    /// <summary>Hangs the loose end: support is the floor's height and rootY the actor's, both in metres.</summary>
    internal void Update(double support, double rootY, double angle)
    {
        var point = Relative(_anchor, _actor).Translation;
        _hinge.Translation = point;
        // The loose end shortens when the chest is close to the floor, as when lying down.
        var length = (float)Math.Clamp((point.Y + rootY - support) / .20, .05, _visual.Scale.Y);
        _hinge.Scale = new(length);
        // Engine pitch, mirrored on Z for the renderer, so a positive angle swings the end forward.
        _hinge.Rotation = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -(float)Math.Max(.06, angle));
    }

    // Places a node under the chest bone so it sits where the file-space matrix puts it in the bind pose.
    private static Node Adopt(Node chest, Node visual, Node node, Matrix4x4 inFile)
    {
        Matrix4x4.Invert(Relative(chest, visual), out var inverse);
        node.LocalMatrix = inFile * inverse;
        return chest.AddChild(node);
    }

    private static Vector3 Linear(int rgb) => new(Channel(rgb >> 16), Channel(rgb >> 8), Channel(rgb));

    private static float Channel(int packed)
    {
        var srgb = (packed & 255) / 255f;
        return srgb <= .04045f ? srgb / 12.92f : MathF.Pow((srgb + .055f) / 1.055f, 2.4f);
    }

    private static Matrix4x4 Relative(Node? node, Node root) => node is null || node == root
        ? Matrix4x4.Identity : node.LocalMatrix * Relative(node.Parent, root);
}
