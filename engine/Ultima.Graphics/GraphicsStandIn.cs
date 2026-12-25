using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The body the Sufficit.Graphics scene draws before the verified model packages arrive: the player from the first
/// frame, and a remote player who joins before the wanderer package is in. It is a humanoid of the villager's build
/// (Ultima.Models.Characters, loaded at runtime) on the player's own body measurements, with six-segment spheres
/// and no shoulder caps, so it is lighter than the villager and gives the character rig the same groups, materials
/// and landmarks. The verified package replaces it when it arrives (GraphicsGameScene.Characters).
/// </summary>
internal sealed class GraphicsStandIn(HumanoidBody body, double[] shirt, double[] pants, double[] skin, double[] hair) : ModelBase
{
    public override string Id => "stand-in.character";
    public override string Name => "Stand-in character";
    public override string Category => "character";

    /// <summary>The player's stand-in, in the villager's shirt and trousers.</summary>
    internal static GraphicsStandIn Villager(HumanoidBody body) =>
        new(body, [.20, .50, .92], [.20, .22, .28], body.Skin.ToArray(), body.Hair.ToArray());

    /// <summary>A remote player's stand-in, in the wanderer's shirt and trousers.</summary>
    internal static GraphicsStandIn Wanderer(HumanoidBody body) =>
        new(body, [.66, .30, .82], [.24, .18, .30], body.Skin.ToArray(), body.Hair.ToArray());

    protected override void Compose(ModelBuilder b)
    {
        var height = body.Height;
        var legH = body.HipHeight;
        var torsoH = height * .82 - legH;
        var armH = body.ShoulderHeight - body.WristHeight;
        var headR = height * .07;
        var legR = height * .040 * body.Build;
        var torsoR = body.TorsoRadius;
        var armR = body.ArmRadius;
        var legX = torsoR * .5;
        var armX = body.ArmOffset;
        var faceWidth = body.FaceWidth;

        b.Material("pants", color: pants)
         .Material("shirt", color: shirt)
         .Material("skin", color: skin)
         .Material("shoe", color: [0.13, 0.10, 0.09])
         .Material("hair", color: hair)
         .Material("eye", color: body.Eyes.ToArray());

        // The static leg, arm and shoe groups give the rig its materials; its articulated limbs replace them.
        b.Group("legs", "pants")
         .CapsuleOn("leg-l", "", 2 * legR, legH, x: -legX, subdivisions: 3)
         .CapsuleOn("leg-r", "", 2 * legR, legH, x: legX, subdivisions: 3);
        b.Group("torso", "shirt").CapsuleOn("torso", "leg-l", 2 * torsoR, torsoH, subdivisions: 3);
        var armOverlap = b.TopOf("torso") - body.WristHeight;
        b.Group("arm-left", "shirt").CapsuleOn("arm-l", "torso", 2 * armR, armH, x: -armX, overlap: armOverlap, subdivisions: 2);
        b.Group("arm-right", "shirt").CapsuleOn("arm-r", "torso", 2 * armR, armH, x: armX, overlap: armOverlap, subdivisions: 2);

        b.Group("neck", "skin").CylinderOn("neck", "torso", 0, 0.9 * headR, 0.9 * headR, 0.7 * headR, tessellation: 10);
        b.Group("head", "skin").SphereAt("head", "neck", 2 * headR, height - 2 * headR, segments: 6, scaleX: faceWidth);
        var handBase = body.WristHeight - .01 * height - 1.3 * armR;
        b.Group("hand-left", "skin").SphereAt("hand-l", "torso", 2.6 * armR, handBase, x: -armX, segments: 6);
        b.Group("hand-right", "skin").SphereAt("hand-r", "torso", 2.6 * armR, handBase, x: armX, segments: 6);
        b.Group("shoes", "shoe")
         .SphereAt("shoe-l", "", 2.5 * legR, 0.55 * legR - 0.6875 * legR, x: -legX, z: 0.9 * legR, segments: 6, scaleY: 0.55, scaleZ: 1.9)
         .SphereAt("shoe-r", "", 2.5 * legR, 0.55 * legR - 0.6875 * legR, x: legX, z: 0.9 * legR, segments: 6, scaleY: 0.55, scaleZ: 1.9);
        var eyeBase = height - headR + 0.1 * headR - 0.11 * headR;
        b.Group("eyes", "eye")
         .SphereAt("eye-l", "head", 0.22 * headR, eyeBase, x: -0.36 * headR * faceWidth, z: 0.9 * headR, segments: 6)
         .SphereAt("eye-r", "head", 0.22 * headR, eyeBase, x: 0.36 * headR * faceWidth, z: 0.9 * headR, segments: 6);
        b.Group("hair", "hair").SphereAt("hair", "head", 2.18 * headR, height - headR + 0.28 * headR - 1.09 * headR * 0.82, z: -0.14 * headR,
            segments: 6, scaleX: faceWidth, scaleY: 0.82, scaleZ: 1.02);
        if (body.EarScale <= 0) return;
        var earSize = .45 * headR * body.EarScale;
        var earX = .94 * headR * faceWidth;
        b.Group("ears", "skin")
         .SphereAt("ear-l", "head", earSize, height - 1.30 * headR, x: -earX, segments: 6, scaleY: 1.4)
         .SphereAt("ear-r", "head", earSize, height - 1.30 * headR, x: earX, segments: 6, scaleY: 1.4);
    }
}
