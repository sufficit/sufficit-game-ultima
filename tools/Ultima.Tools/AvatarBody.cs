using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>
/// Replaces the body surface of a layered avatar with another reduction of the same source body, keeping the
/// avatar's skeleton, material and garments. Joints are matched by name, since each export orders them itself.
/// </summary>
internal static class AvatarBody
{
    internal static int Run(Options options)
    {
        options.Validate(3, 3);
        var avatar = new Glb(options.Arguments[0]);
        var body = new Glb(options.Arguments[1]);
        var target = avatar.Meshes.Single(mesh => mesh?["name"]?.GetValue<string>() == "base")!["primitives"]![0]!;
        var source = body.Meshes.Single()!["primitives"]!.AsArray().Single()!;
        int Accessor(string name) => source["attributes"]![name]!.GetValue<int>();

        var order = JointNames(avatar);
        var remap = JointNames(body).Select(name => Array.IndexOf(order, name)).ToArray();
        if (remap.Any(index => index < 0)) throw new InvalidDataException("The body uses a joint the avatar does not have.");
        var joints = body.ReadJoints(Accessor("JOINTS_0"));
        var weights = body.ReadFloats(Accessor("WEIGHTS_0")).SelectMany(row => row).ToArray();
        // A joint without weight keeps slot zero, as glTF asks.
        for (var i = 0; i < joints.Length; i++) joints[i] = weights[i] > 0 ? (ushort)remap[joints[i]] : (ushort)0;
        var points = body.ReadVectors(Accessor("POSITION"));
        if (points.Length > ushort.MaxValue) throw new InvalidDataException("The body needs 16-bit triangle indices.");

        // Each new accessor takes the slot of the one it replaces, so nothing else is renumbered.
        int Slot(string name) => target["attributes"]![name]!.GetValue<int>();
        avatar.Replace(Slot("POSITION"), avatar.SetVectors(points, null));
        avatar.Replace(Slot("NORMAL"), avatar.SetVectors(body.ReadVectors(Accessor("NORMAL")), null));
        avatar.Replace(Slot("TEXCOORD_0"), avatar.AppendFloats(body.ReadFloats(Accessor("TEXCOORD_0")).SelectMany(row => row).ToArray(), "VEC2"));
        avatar.Replace(Slot("JOINTS_0"), avatar.AppendUShorts(joints, "VEC4"));
        avatar.Replace(Slot("WEIGHTS_0"), avatar.AppendFloats(weights, "VEC4"));
        var triangles = body.ReadTriangleIndices(source["indices"]!.GetValue<int>());
        avatar.Replace(target["indices"]!.GetValue<int>(), avatar.AppendUShorts(triangles.Select(index => (ushort)index).ToArray(), "SCALAR"));
        avatar.Compact();
        avatar.Write(options.Arguments[2]);
        Console.WriteLine($"Replaced the body with {points.Length} vertices and {triangles.Length / 3} triangles.");
        return 0;
    }

    private static string[] JointNames(Glb glb)
    {
        var nodes = glb.Metadata["nodes"]!.AsArray();
        return glb.Metadata["skins"]![0]!["joints"]!.AsArray().Select(joint => nodes[joint!.GetValue<int>()]!["name"]!.GetValue<string>()).ToArray();
    }
}
