using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

/// <summary>Reads and rewrites the embedded buffer of an uncompressed glTF 2.0 binary.</summary>
internal sealed partial class Glb
{
    private const uint Magic = 0x46546c67;
    private const uint JsonChunk = 0x4e4f534a;
    private const uint BinaryChunk = 0x004e4942;
    private readonly MemoryStream _binary = new();
    internal JsonObject Metadata { get; }
    internal JsonArray Meshes => Metadata["meshes"]!.AsArray();
    private JsonArray Accessors => Metadata["accessors"]!.AsArray();
    private JsonArray Views => Metadata["bufferViews"]!.AsArray();

    internal Glb(string path)
    {
        using var file = File.OpenRead(path);
        using var reader = new BinaryReader(file);
        if (reader.ReadUInt32() != Magic || reader.ReadUInt32() != 2 || reader.ReadUInt32() != file.Length)
            throw new InvalidDataException("Expected a glTF 2.0 binary.");
        Metadata = JsonNode.Parse(ReadChunk(reader, JsonChunk))!.AsObject();
        _binary.Write(ReadChunk(reader, BinaryChunk));
        if (file.Position != file.Length || Metadata["buffers"] is not JsonArray { Count: 1 } buffers ||
            buffers[0]!["uri"] is not null || buffers[0]!["byteLength"]!.GetValue<int>() > _binary.Length)
            throw new InvalidDataException("Expected a single embedded glTF buffer.");
    }

    private static byte[] ReadChunk(BinaryReader reader, uint expected)
    {
        var length = reader.ReadInt32();
        if (reader.ReadUInt32() != expected || length < 0 || length % 4 != 0 ||
            length > reader.BaseStream.Length - reader.BaseStream.Position)
            throw new InvalidDataException("Invalid GLB chunk.");
        return reader.ReadBytes(length);
    }

    internal Vector3[] ReadVectors(int index)
    {
        var (offset, stride, count) = ReadLayout(index, 12, "VEC3", 5126);
        var result = new Vector3[count];
        var bytes = _binary.GetBuffer();
        for (var i = 0; i < count; i++)
        {
            var point = bytes.AsSpan(offset + i * stride, 12);
            result[i] = new Vector3(BinaryPrimitives.ReadSingleLittleEndian(point),
                BinaryPrimitives.ReadSingleLittleEndian(point[4..]), BinaryPrimitives.ReadSingleLittleEndian(point[8..]));
        }
        return result;
    }

    internal int SetVectors(ReadOnlySpan<Vector3> points, int? index)
    {
        if (points.IsEmpty) throw new InvalidDataException("A vector accessor cannot be empty.");
        if (index is not int previous) return AppendVectors(points);
        var (offset, stride, count) = ReadLayout(previous, 12, "VEC3", 5126);
        if (count != points.Length) throw new InvalidDataException("A morph must match its vertex count.");
        var accessor = Accessors[previous]!;
        SetBounds(accessor, points);
        WriteVectors(offset, stride, points);
        return previous;
    }

    private int AppendVectors(ReadOnlySpan<Vector3> points)
    {
        _binary.Position = _binary.Length;
        Align(_binary, 0);
        var offset = (int)_binary.Length;
        _binary.SetLength(offset + 12L * points.Length);
        Views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = offset, ["byteLength"] = points.Length * 12, ["target"] = 34962 });
        var accessor = new JsonObject
        {
            ["bufferView"] = Views.Count - 1, ["componentType"] = 5126, ["count"] = points.Length, ["type"] = "VEC3"
        };
        SetBounds(accessor, points);
        WriteVectors(offset, 12, points);
        Accessors.Add(accessor);
        return Accessors.Count - 1;
    }

    private void WriteVectors(int offset, int stride, ReadOnlySpan<Vector3> points)
    {
        var bytes = _binary.GetBuffer();
        for (var i = 0; i < points.Length; i++)
        {
            var destination = bytes.AsSpan(offset + i * stride, 12);
            BinaryPrimitives.WriteSingleLittleEndian(destination, points[i].X);
            BinaryPrimitives.WriteSingleLittleEndian(destination[4..], points[i].Y);
            BinaryPrimitives.WriteSingleLittleEndian(destination[8..], points[i].Z);
        }
    }

    private static void SetBounds(JsonNode accessor, ReadOnlySpan<Vector3> points)
    {
        var min = points[0];
        var max = points[0];
        foreach (var point in points)
        {
            if (!float.IsFinite(point.X) || !float.IsFinite(point.Y) || !float.IsFinite(point.Z))
                throw new InvalidDataException("Vertex coordinates must be finite.");
            min = Vector3.Min(min, point);
            max = Vector3.Max(max, point);
        }
        accessor["min"] = new JsonArray(min.X, min.Y, min.Z);
        accessor["max"] = new JsonArray(max.X, max.Y, max.Z);
    }

    private (int Offset, int Stride, int Count) ReadLayout(int index, int size, string type, int component)
    {
        var accessor = Accessors[index]!;
        if (accessor["type"]!.GetValue<string>() != type || accessor["componentType"]!.GetValue<int>() != component ||
            accessor["sparse"] is not null)
            throw new InvalidDataException("Unsupported glTF accessor layout.");
        var view = Views[accessor["bufferView"]!.GetValue<int>()]!;
        var localOffset = accessor["byteOffset"]?.GetValue<int>() ?? 0;
        var viewOffset = view["byteOffset"]?.GetValue<int>() ?? 0;
        var stride = view["byteStride"]?.GetValue<int>() ?? size;
        var count = accessor["count"]!.GetValue<int>();
        var bytes = (count - 1L) * stride + localOffset + size;
        if (count <= 0 || localOffset < 0 || viewOffset < 0 || stride < size || bytes > view["byteLength"]!.GetValue<int>() ||
            viewOffset + bytes > _binary.Length)
            throw new InvalidDataException("glTF accessor exceeds its buffer.");
        return (viewOffset + localOffset, stride, count);
    }

    internal void Write(string path)
    {
        _binary.Position = _binary.Length;
        Align(_binary, 0);
        Metadata["buffers"]![0]!["byteLength"] = _binary.Length;
        using var json = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(Metadata.ToJsonString()));
        var jsonBytes = json.ToArray();
        var jsonLength = (jsonBytes.Length + 3) & ~3;
        var target = Path.GetFullPath(path);
        var pending = target + "." + Guid.NewGuid().ToString("N") + ".partial";
        try
        {
            using (var file = File.Create(pending))
            using (var writer = new BinaryWriter(file))
            {
                writer.Write(Magic);
                writer.Write(2);
                writer.Write(checked((uint)(28 + jsonLength + _binary.Length)));
                writer.Write(jsonLength);
                writer.Write(JsonChunk);
                writer.Write(jsonBytes);
                Align(file, (byte)' ');
                writer.Write(checked((uint)_binary.Length));
                writer.Write(BinaryChunk);
                _binary.WriteTo(file);
            }
            File.Move(pending, target, overwrite: true);
        }
        finally { File.Delete(pending); }
    }

    private static void Align(Stream stream, byte value)
    {
        while (stream.Position % 4 != 0) stream.WriteByte(value);
    }
}
