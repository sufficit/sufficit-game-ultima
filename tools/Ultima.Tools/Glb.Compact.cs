using System.Buffers.Binary;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal sealed partial class Glb
{
    /// <summary>Reads unsigned 8-bit or 16-bit VEC4 joints as one flat list.</summary>
    internal ushort[] ReadJoints(int index)
    {
        var component = Accessors[index]!["componentType"]!.GetValue<int>();
        var size = component switch { 5121 => 1, 5123 => 2, _ => throw new InvalidDataException("Expected unsigned joint indices.") };
        var (offset, stride, count) = ReadLayout(index, size * 4, "VEC4", component);
        var bytes = _binary.GetBuffer();
        var joints = new ushort[count * 4];
        for (var i = 0; i < joints.Length; i++)
        {
            var at = offset + i / 4 * stride + i % 4 * size;
            joints[i] = size == 1 ? bytes[at] : BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(at, 2));
        }
        return joints;
    }

    /// <summary>Drops the buffer views no accessor or image uses any more and packs the rest.</summary>
    internal void Compact()
    {
        var users = Accessors.Concat(Metadata["images"] as JsonArray ?? []).Where(user => user?["bufferView"] is not null).ToArray();
        var kept = users.Select(user => user!["bufferView"]!.GetValue<int>()).Distinct().Order().ToArray();
        var source = _binary.ToArray();
        var packed = new MemoryStream();
        var views = new JsonArray();
        var moved = new Dictionary<int, int>();
        foreach (var index in kept)
        {
            var view = Views[index]!.DeepClone();
            Align(packed, 0);
            var offset = (int)packed.Position;
            packed.Write(source, view["byteOffset"]?.GetValue<int>() ?? 0, view["byteLength"]!.GetValue<int>());
            view["byteOffset"] = offset;
            moved[index] = views.Count;
            views.Add(view);
        }
        foreach (var user in users) user!["bufferView"] = moved[user["bufferView"]!.GetValue<int>()];
        Metadata["bufferViews"] = views;
        _binary.SetLength(0);
        packed.WriteTo(_binary);
    }
}
