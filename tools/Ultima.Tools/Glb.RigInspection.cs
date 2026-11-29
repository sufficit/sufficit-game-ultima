using System.Buffers.Binary;
using System.Text.Json;

namespace Ultima.Tools;

internal sealed partial class Glb
{
    internal static int InspectRig(Options options)
    {
        options.Validate(1, 1);
        var glb = new Glb(options.Arguments[0]);
        var skins = glb.Metadata["skins"]!.AsArray();
        var nodes = glb.Metadata["nodes"]!.AsArray();
        var joints = skins.SelectMany(skin => skin!["joints"]!.AsArray())
            .Select(joint => joint!.GetValue<int>()).Distinct().ToArray();
        var names = joints.Select(joint => nodes[joint]!["name"]!.GetValue<string>()).ToArray();
        if (names.Length != names.Distinct().Count())
            throw new InvalidDataException("The joint names must be unique.");
        var triangles = 0;
        var primitives = 0;
        foreach (var node in nodes.Where(node => node?["mesh"] is not null && node["skin"] is not null))
        {
            var skin = skins[node!["skin"]!.GetValue<int>()]!;
            var localJointCount = skin["joints"]!.AsArray().Count;
            foreach (var primitive in glb.Meshes[node["mesh"]!.GetValue<int>()]!["primitives"]!.AsArray())
            {
                primitives++;
                var count = glb.Accessors[primitive!["indices"]!.GetValue<int>()]!["count"]!.GetValue<int>();
                if ((primitive["mode"]?.GetValue<int>() ?? 4) != 4 || count <= 0 || count % 3 != 0)
                    throw new InvalidDataException("Expected indexed triangle primitives.");
                triangles += count / 3;
                glb.VerifyWeights(primitive["attributes"]!.AsObject(), localJointCount);
            }
        }
        if (primitives == 0) throw new InvalidDataException("Expected at least one skinned primitive.");
        Console.WriteLine(JsonSerializer.Serialize(new { skins = skins.Count, joints = names.Length, primitives, triangles, names }));
        return 0;
    }

    private void VerifyWeights(System.Text.Json.Nodes.JsonObject attributes, int joints)
    {
        var idAccessor = attributes["JOINTS_0"]!.GetValue<int>();
        var component = Accessors[idAccessor]!["componentType"]!.GetValue<int>();
        var size = component switch
        {
            5121 => 1,
            5123 => 2,
            _ => throw new InvalidDataException("Joint IDs must use unsigned byte or unsigned short.")
        };
        var (idOffset, idStride, count) = ReadLayout(idAccessor, size * 4, "VEC4", component);
        var (weightOffset, weightStride, weightCount) = ReadLayout(attributes["WEIGHTS_0"]!.GetValue<int>(), 16, "VEC4", 5126);
        var vertexCount = Accessors[attributes["POSITION"]!.GetValue<int>()]!["count"]!.GetValue<int>();
        if (count != weightCount || count != vertexCount) throw new InvalidDataException("Mismatched skin attributes.");
        var bytes = _binary.GetBuffer();
        for (var i = 0; i < count; i++)
        {
            var sum = 0f;
            for (var lane = 0; lane < 4; lane++)
            {
                var id = idOffset + i * idStride + lane * size;
                var joint = size == 1 ? bytes[id] : BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(id, 2));
                var weight = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(weightOffset + i * weightStride + lane * 4, 4));
                if (joint >= joints || !float.IsFinite(weight) || weight < 0)
                    throw new InvalidDataException("Invalid skin weight or joint index.");
                sum += weight;
            }
            if (Math.Abs(sum - 1f) > .001f) throw new InvalidDataException("Skin weights must sum to one.");
        }
    }
}
