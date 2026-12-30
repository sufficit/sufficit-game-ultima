using System.Numerics;
using Sufficit.Graphics;
using Sufficit.Graphics.Animation;
using Sufficit.Graphics.Assets;
using Sufficit.Graphics.Geometry;
using Ultima.Models.Core;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// One character model repeated as an animated crowd (?crowd=): the walk baked in the descriptor moves a skin of five
/// joints, and each distance level is a single mesh, so the library draws every copy of a level in one instanced draw.
/// </summary>
internal sealed class GraphicsCrowd
{
    internal const float CoarseFrom = 24, DrawDistance = 75;

    internal GraphicsCrowd(ModelDescriptor descriptor, int count)
    {
        var walk = descriptor.CrowdWalk is { Version: 1 } clip ? clip
            : throw new ArgumentException("The model has no crowd walk.", nameof(descriptor));
        var material = new Material { Name = "crowd", MetallicFactor = 0, RoughnessFactor = .9f };
        var colors = descriptor.Materials.ToDictionary(m => m.Id, m => new Vector4((float)m.Color[0], (float)m.Color[1], (float)m.Color[2], 1), StringComparer.Ordinal);
        var fine = Merge("crowd-high-" + descriptor.Id, descriptor.Groups, colors, material, false);
        var coarse = Merge("crowd-low-" + descriptor.Id,
            descriptor.Groups.Where(group => group.Id != "eyes" && !group.Id.StartsWith("hand-", StringComparison.Ordinal)), colors, material, true);
        var (skin, animation) = Walk(walk);
        Crowd = new SkinnedCrowd(new Node("crowd-template") { Mesh = fine, Skin = skin }, count, [animation], "crowd-" + descriptor.Id);
        Crowd.AddLevel(coarse, CoarseFrom);
        Crowd.ShadowMesh = coarse;
        foreach (var level in Crowd.Levels) level.Node.Instances!.DrawDistance = DrawDistance;
    }

    internal SkinnedCrowd Crowd { get; }

    /// <summary>The joint a vertex follows: trunk, left leg, right leg, left arm or right arm.</summary>
    internal static ushort Joint(string group, float x) => group switch
    {
        "legs" or "shoes" => (ushort)(x < 0 ? 1 : 2),
        "arm-left" or "hand-left" => 3,
        "arm-right" or "hand-right" => 4,
        _ => 0,
    };

    private static Mesh Merge(string name, IEnumerable<PartGroup> groups, Dictionary<string, Vector4> colors, Material material, bool coarse)
    {
        var (positions, normals, tints) = (new List<Vector3>(), new List<Vector3>(), new List<Vector4>());
        var (joints, indices) = (new List<JointIndices>(), new List<uint>());
        foreach (var group in groups)
        {
            var part = GraphicsModelBuilder.Group(group, null, coarse);
            var tint = colors.GetValueOrDefault(group.Material, Vector4.One);
            var start = (uint)positions.Count;
            for (var i = 0; i < part.Positions.Length; i++)
            {
                positions.Add(part.Positions[i]);
                normals.Add(part.Normals![i]);
                tints.Add(part.Colors is { } own ? own[i] * tint : tint);
                joints.Add(new JointIndices(Joint(group.Id, part.Positions[i].X), 0, 0, 0));
            }
            foreach (var index in part.Indices!) indices.Add(start + index);
        }
        var weights = new Vector4[positions.Count];
        Array.Fill(weights, Vector4.UnitX);
        return MeshBuilder.ToMesh(name, new MeshPrimitive
        {
            Positions = [.. positions], Normals = [.. normals], Colors = [.. tints], Joints = [.. joints], Weights = weights,
            Indices = [.. indices], Material = material,
        });
    }

    // The engine reads each limb's height and turns from the baked walk; the scene only hands them to its joints.
    internal static (Skin Skin, AnimationClip Clip) Walk(SkeletalClip walk)
    {
        var skin = new Skin();
        var animation = new AnimationClip { Name = "walk" };
        var inverse = new Matrix4x4[walk.Bones];
        var times = WorldCrowdWalk.Times(walk);
        for (var bone = 0; bone < walk.Bones; bone++)
        {
            var (pivot, turns) = WorldCrowdWalk.Limb(walk, bone);
            var values = new float[turns.Length * 4];
            for (var frame = 0; frame < turns.Length; frame++)
                (values[frame * 4], values[frame * 4 + 3]) = (turns[frame].X, turns[frame].W);
            var joint = new Node("crowd-joint-" + bone) { Translation = new(0, pivot, 0) };
            skin.Joints.Add(joint);
            inverse[bone] = Matrix4x4.CreateTranslation(0, -pivot, 0);
            animation.Channels.Add(new AnimationChannel
            {
                Target = joint, Path = AnimationPath.Rotation,
                Sampler = new AnimationSampler { Times = times, Values = values, Components = 4, Interpolation = Interpolation.Linear },
            });
        }
        skin.InverseBindMatrices = inverse;
        return (skin, animation);
    }
}
