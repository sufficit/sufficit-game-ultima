using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>
/// Gives the garments texture coordinates and a cloth normal map. Each garment is unwrapped as tubes: the
/// torso around the body's vertical axis and each sleeve or leg around its own limb, measured in metres so
/// the thread pattern keeps its real size. The line where a tube closes sits where a garment has a seam:
/// under the arm, inside the leg and down one side of the torso.
/// </summary>
internal static class AvatarFabric
{
    private static readonly (string Mesh, string Fabric, double Depth)[] Garments =
    [
        ("outfit-shirt", "weave", .55), ("outfit-hood", "weave", .55), ("outfit-trousers", "twill", .7), ("outfit-boots", "leather", .8)
    ];

    internal static int Run(Options options)
    {
        options.Validate(2, 2);
        var glb = new Glb(options.Arguments[0]);
        var nodes = glb.Metadata["nodes"]!.AsArray();
        var skin = glb.Metadata["skins"]![0]!;
        var names = skin["joints"]!.AsArray().Select(joint => nodes[joint!.GetValue<int>()]!["name"]!.GetValue<string>()).ToArray();
        // A joint's rest position is the translation of its inverted bind matrix.
        var rest = glb.ReadFloats(skin["inverseBindMatrices"]!.GetValue<int>()).Select(m =>
            Matrix4x4.Invert(new Matrix4x4(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]),
                out var world) ? world.Translation : throw new InvalidDataException("A bind matrix cannot be inverted.")).ToArray();
        Vector3 Joint(string name) => rest[Array.IndexOf(names, name)];

        var textures = new Dictionary<string, int>();
        var materials = glb.List("materials");
        var done = 0;
        foreach (var (meshName, fabric, depth) in Garments)
        {
            var mesh = glb.Meshes.FirstOrDefault(candidate => candidate?["name"]?.GetValue<string>() == meshName);
            if (mesh is null) continue;
            var primitive = mesh["primitives"]!.AsArray().Single()!;
            var attributes = primitive["attributes"]!.AsObject();
            if (attributes.ContainsKey("TEXCOORD_0")) throw new InvalidDataException($"{meshName} already has texture coordinates.");
            var points = glb.ReadVectors(attributes["POSITION"]!.GetValue<int>());
            var joints = glb.ReadJoints(attributes["JOINTS_0"]!.GetValue<int>());
            var weights = glb.ReadFloats(attributes["WEIGHTS_0"]!.GetValue<int>());
            var tubes = new int[points.Length];
            for (var i = 0; i < points.Length; i++)
            {
                var lead = Enumerable.Range(0, 4).MaxBy(slot => weights[i][slot]);
                tubes[i] = Tube(names[joints[i * 4 + lead]]);
            }
            var coordinates = new float[points.Length * 2];
            for (var tube = 0; tube < 5; tube++)
            {
                var members = Enumerable.Range(0, points.Length).Where(i => tubes[i] == tube).ToArray();
                if (members.Length == 0) continue;
                var side = tube is 1 or 3 ? "_l" : "_r";
                var (origin, end, away) = tube switch
                {
                    0 => (new Vector3(0, 0, Joint("spine_02").Z), new Vector3(0, 1, Joint("spine_02").Z), Vector3.UnitX),
                    1 or 2 => (Joint("upperarm" + side), Joint("hand" + side), Vector3.UnitY),
                    _ => (Joint("thigh" + side), Joint("foot" + side), new Vector3(MathF.Sign(Joint("thigh" + side).X), 0, 0))
                };
                var axis = Vector3.Normalize(end - origin);
                // The tube closes opposite `away`: under the arm, inside the leg, at one side of the torso.
                var first = Vector3.Normalize(away - axis * Vector3.Dot(away, axis));
                var second = Vector3.Cross(axis, first);
                Vector3 Radial(int i) => points[i] - origin - axis * Vector3.Dot(points[i] - origin, axis);
                var radius = members.Average(i => Radial(i).Length());
                // A whole number of tiles around, so the pattern meets itself where the tube closes.
                var around = Math.Max(1, Math.Round(2 * Math.PI * radius / FabricTexture.TileMetres));
                foreach (var i in members)
                {
                    var radial = Radial(i);
                    coordinates[i * 2] = (float)(Math.Atan2(Vector3.Dot(radial, second), Vector3.Dot(radial, first)) / (2 * Math.PI) * around);
                    coordinates[i * 2 + 1] = (float)(Vector3.Dot(points[i] - origin, axis) / FabricTexture.TileMetres);
                }
            }
            attributes["TEXCOORD_0"] = glb.AppendFloats(coordinates, "VEC2");
            if (!textures.TryGetValue(fabric, out var texture))
                textures[fabric] = texture = glb.AppendTexture(FabricTexture.NormalMap(fabric), "fabric-" + fabric, "image/png", repeat: true);
            materials[primitive["material"]!.GetValue<int>()]!["normalTexture"] = new JsonObject { ["index"] = texture, ["scale"] = depth };
            done++;
        }
        if (done == 0) throw new InvalidDataException("No garment meshes were found.");
        glb.Write(options.Arguments[1]);
        Console.WriteLine($"Unwrapped {done} garments with {textures.Count} cloth patterns.");
        return 0;
    }

    // 0 torso, 1 left arm, 2 right arm, 3 left leg, 4 right leg, by the joint a vertex follows most.
    private static int Tube(string joint)
    {
        var left = joint.EndsWith("_l", StringComparison.Ordinal);
        if (!left && !joint.EndsWith("_r", StringComparison.Ordinal)) return 0;
        var part = joint[..^2];
        if (part is "thigh" or "calf" or "foot" or "ball") return left ? 3 : 4;
        return part == "clavicle" ? 0 : left ? 1 : 2;
    }
}
