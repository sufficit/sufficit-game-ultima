using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsCastSkin
{
    // What the player's dressed avatar adds to the cast's appearance (character-appearance.js): a complexion image
    // other than the one in the avatar file, the hood of the hoodie variant and the garment morphs that the engine's
    // skin placement weighs every frame.
    private static readonly string[] FabricMaterials = ["outfit-shirt", "outfit-trousers", "outfit-hood"];
    private Texture? _skinImage;
    private Image? _eyeImage;
    private int _skinImageTone = 0xd99d81;

    /// <summary>
    /// Draws the skin with another complexion image (JPEG bytes) whose mean colour is <paramref name="tone"/>; the
    /// body's tone then tints the image relative to that mean, so the image keeps its detail.
    /// </summary>
    internal void UseSkinImage(byte[] jpeg, int tone, string name)
    {
        _skinImage = new Texture { Name = name, Image = new Image { Name = name, MimeType = "image/jpeg", Data = jpeg } };
        _skinImageTone = tone;
        _style = null;
    }

    /// <summary>Draws the eyes with an image whose iris already has the body's colour.</summary>
    internal void UseEyeImage(Image image)
    {
        _eyeImage = image;
        _style = null;
    }

    // The eye image colours and lights the eye (the file uses it for both), with the file's own sampler.
    private Material? PaintedEyes(Material? material)
    {
        if (_eyeImage is not { } image || material is not { Name: "avatar-eyes", BaseColorTexture: { } old }) return material;
        var painted = material.Clone();
        var texture = new Texture { Name = image.Name, Image = image, Sampler = old.Texture.Sampler };
        painted.BaseColorTexture = new TextureReference { Texture = texture, TexCoord = old.TexCoord, Transform = old.Transform };
        if (material.EmissiveTexture is { } glow)
            painted.EmissiveTexture = new TextureReference { Texture = texture, TexCoord = glow.TexCoord, Transform = glow.Transform };
        return painted;
    }

    /// <summary>Shows or hides the hood the long-sleeve file carries; only the hoodie variant wears it.</summary>
    internal void ShowHood(bool visible)
    {
        foreach (var (node, original) in _meshes)
            if (original.Primitives.Any(primitive => primitive.Material?.Name == "outfit-hood")) node.Visible = visible;
    }

    /// <summary>
    /// Applies the garment morphs from the engine's skin placement (PlayerSkinPlacement): seven weights per fabric
    /// slot (shirt, trousers, hood) from index <see cref="PlayerSkinPlacement.Fabric"/>.
    /// </summary>
    internal void Fabric(ReadOnlySpan<double> placed)
    {
        foreach (var (node, slot) in _fabrics)
        {
            var weights = node.MorphWeights ??= new float[PlayerSkinPlacement.FabricTargets];
            for (var i = 0; i < weights.Length && i < PlayerSkinPlacement.FabricTargets; i++)
                weights[i] = (float)placed[PlayerSkinPlacement.Fabric + slot * PlayerSkinPlacement.FabricTargets + i];
        }
    }

    // The meshes that carry garment morphs and their fabric slot, found once: the weights change every frame.
    private readonly (Node Node, int Slot)[] _fabrics;

    private static (Node, int)[] FabricNodes((Node Node, Mesh Original)[] meshes)
    {
        var fabrics = new List<(Node, int)>();
        foreach (var (node, original) in meshes)
        {
            var slot = original.Primitives.Select(primitive => Array.IndexOf(FabricMaterials, primitive.Material?.Name)).FirstOrDefault(index => index >= 0, -1);
            if (slot >= 0 && original.Primitives.Any(primitive => primitive.Targets.Count > 0)) fabrics.Add((node, slot));
        }
        return fabrics.ToArray();
    }

    /// <summary>The actor-space position of a bone by name, or null when the skeleton has no such bone.</summary>
    internal Vector3? ActorTranslation(string bone) => Bone(bone) is { } node ? ActorTranslation(node) : null;

    /// <summary>The actor-space position of a node under the actor.</summary>
    internal Vector3 ActorTranslation(Node node) => Relative(node, _actor).Translation;

    /// <summary>A bone by name, or null when the skeleton has no such bone.</summary>
    internal Node? Bone(string name) => _bones.GetValueOrDefault(name);

    // The skin material for a style: the complexion image when one was given, and the tint relative to its tone.
    private (Texture? Image, Vector3 Reference) SkinImage => (_skinImage, WorldColour.Linear(_skinImageTone));
}
