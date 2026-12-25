using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The meshes one character model shares among its bodies: a mesh per descriptor group and, for humanoids, the
/// articulated limbs the rig draws instead of the static leg and arm groups, with the measurements of the Babylon.js
/// rig for a body without an anatomy packet.
/// </summary>
internal sealed class GraphicsCharacterModel
{
    internal const double Height = 1.75, ShoulderRatio = .80518, HipHeight = Height * .44, LegRadius = Height * .039;
    internal const double AnkleHeight = LegRadius * 1.25 * .55, LegSegment = (HipHeight - AnkleHeight + .004) / 2;
    internal const double LegSpacing = Height * .052, ShoeOffset = .9 * LegRadius, ArmOffset = Height * .10067;
    internal const double UpperArm = Height * .17, Forearm = Height * .18, ArmRadius = Height * .026;

    internal GraphicsCharacterModel(ModelDescriptor descriptor, Dictionary<string, Material> materials, Material ink)
    {
        Robed = descriptor.Groups.Any(group => group.Id == "robe");
        foreach (var group in descriptor.Groups)
        {
            var material = Materials[group.Id] = materials.GetValueOrDefault(group.Material);
            Groups[group.Id] = MeshBuilder.ToMesh($"model-{descriptor.Id}-{group.Id}", GraphicsModelBuilder.Group(group, material));
        }
        Eye = Mark("eye", .023, .018, ink);
        Brow = Mark("brow", .038, .009, ink);
        Mouth = Mark("mouth", .048, .008, ink);
        if (Robed) return;
        var pants = Materials.GetValueOrDefault("legs");
        var shirt = Materials.GetValueOrDefault("arm-left");
        Leg = Limb("leg", LegSegment, LegSegment + .085, LegRadius, pants);
        UpperArmMesh = Limb("upper-arm", UpperArm, UpperArm + ArmRadius, ArmRadius, shirt);
        ForearmMesh = Limb("forearm", Forearm, Forearm + ArmRadius, ArmRadius, shirt);
        Shoe = ShoeMesh(LegRadius, Materials.GetValueOrDefault("shoes"));
    }

    /// <summary>Whether the body is a robe without articulated legs and arms: a model with a "robe" group.</summary>
    internal bool Robed { get; }

    /// <summary>The material of each descriptor group, for the articulated limbs that replace a group.</summary>
    internal Dictionary<string, Material?> Materials { get; } = new(StringComparer.Ordinal);

    /// <summary>One mesh per descriptor group, in model space (origin at the feet).</summary>
    internal Dictionary<string, Mesh> Groups { get; } = new(StringComparer.Ordinal);

    internal Mesh Eye { get; }

    internal Mesh Brow { get; }

    internal Mesh Mouth { get; }

    internal Mesh? Leg { get; }

    internal Mesh? UpperArmMesh { get; }

    internal Mesh? ForearmMesh { get; }

    internal Mesh? Shoe { get; }

    // A capsule hanging from its joint: centred half a segment below the pivot.
    internal static Mesh Limb(string name, double length, double height, double radius, Material? material)
    {
        var capsule = MeshBuilder.Capsule((float)radius, (float)height, 8, 3, material);
        var drop = new Vector3(0, (float)(height / 2 + length / 2), 0);
        capsule.Positions = Array.ConvertAll(capsule.Positions, p => p - drop);
        return MeshBuilder.ToMesh(name, capsule);
    }

    // The shoe the rig hangs from the ankle: a sphere flattened and stretched forward.
    internal static Mesh ShoeMesh(double legRadius, Material? material) =>
        MeshBuilder.ToMesh("shoe", Scaled(MeshBuilder.Sphere((float)(1.25 * legRadius), 10, 8, material), new(1, .55f, 1.9f)));

    // A flattened ink sphere, as the rig's facial features.
    private static Mesh Mark(string name, double width, double height, Material ink) =>
        MeshBuilder.ToMesh("face-" + name, Scaled(MeshBuilder.Sphere(.5f, 8, 5, ink), new((float)width, (float)height, .012f)));

    private static MeshPrimitive Scaled(MeshPrimitive shape, Vector3 scale)
    {
        shape.Positions = Array.ConvertAll(shape.Positions, p => p * scale);
        if (shape.Normals is { } normals) shape.Normals = Array.ConvertAll(normals, n => Vector3.Normalize(n / scale));
        return shape;
    }
}
