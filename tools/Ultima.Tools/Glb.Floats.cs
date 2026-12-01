using System.Buffers.Binary;

namespace Ultima.Tools;

internal sealed partial class Glb
{
    /// <summary>Reads a float accessor as rows of SCALAR, VEC2, VEC3, VEC4 or MAT4 components.</summary>
    internal float[][] ReadFloats(int index)
    {
        var type = Accessors[index]!["type"]!.GetValue<string>();
        var components = type switch
        {
            "SCALAR" => 1,
            "VEC2" => 2,
            "VEC3" => 3,
            "VEC4" => 4,
            "MAT4" => 16,
            _ => throw new InvalidDataException($"Unsupported accessor type {type}.")
        };
        var (offset, stride, count) = ReadLayout(index, components * 4, type, 5126);
        var bytes = _binary.GetBuffer();
        var rows = new float[count][];
        for (var i = 0; i < count; i++)
        {
            rows[i] = new float[components];
            for (var c = 0; c < components; c++)
                rows[i][c] = BinaryPrimitives.ReadSingleLittleEndian(bytes.AsSpan(offset + i * stride + c * 4, 4));
        }
        return rows;
    }
}
