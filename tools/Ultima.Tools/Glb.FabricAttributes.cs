using System.Buffers.Binary;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal sealed partial class Glb
{
    internal int[] ReadTriangleIndices(int index)
    {
        var component = Accessors[index]!["componentType"]!.GetValue<int>();
        var size = component switch
        {
            5121 => 1,
            5123 => 2,
            5125 => 4,
            _ => throw new InvalidDataException("Expected unsigned garment indices.")
        };
        var (offset, stride, count) = ReadLayout(index, size, "SCALAR", component);
        if (count % 3 != 0) throw new InvalidDataException("Expected complete garment triangles.");
        var indices = new int[count];
        var bytes = _binary.GetBuffer();
        for (var i = 0; i < count; i++)
        {
            var source = bytes.AsSpan(offset + i * stride, size);
            indices[i] = size switch
            {
                1 => source[0],
                2 => BinaryPrimitives.ReadUInt16LittleEndian(source),
                _ => checked((int)BinaryPrimitives.ReadUInt32LittleEndian(source))
            };
        }
        return indices;
    }

    /// <summary>Stores an opaque linear tint in normalized RGBA bytes for glTF COLOR_0.</summary>
    internal int SetFabricTint(ReadOnlySpan<byte> tones, int? index)
    {
        int offset, stride, accessorIndex;
        if (index is int existing)
        {
            (offset, stride, var count) = ReadLayout(existing, 4, "VEC4", 5121);
            if (tones.Length != count || Accessors[existing]!["normalized"]?.GetValue<bool>() != true)
                throw new InvalidDataException("Expected one normalized garment tint per vertex.");
            accessorIndex = existing;
        }
        else
        {
            _binary.Position = _binary.Length;
            Align(_binary, 0);
            offset = checked((int)_binary.Length);
            stride = 4;
            var length = checked(tones.Length * stride);
            _binary.SetLength(offset + (long)length);
            Views.Add(new JsonObject
            {
                ["buffer"] = 0, ["byteOffset"] = offset, ["byteLength"] = length, ["target"] = 34962
            });
            accessorIndex = Accessors.Count;
            Accessors.Add(new JsonObject
            {
                ["bufferView"] = Views.Count - 1, ["componentType"] = 5121, ["normalized"] = true,
                ["count"] = tones.Length, ["type"] = "VEC4"
            });
        }

        var bytes = _binary.GetBuffer();
        for (var i = 0; i < tones.Length; i++)
        {
            var pixel = bytes.AsSpan(offset + i * stride, 4);
            pixel[..3].Fill(tones[i]);
            pixel[3] = 255;
        }
        return accessorIndex;
    }
}
