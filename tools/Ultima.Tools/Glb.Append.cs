using System.Buffers.Binary;
using System.Text.Json.Nodes;

namespace Ultima.Tools;

internal sealed partial class Glb
{
    /// <summary>Appends raw bytes as a buffer view and returns its index. Target is a glTF buffer target or null.</summary>
    internal int AppendView(ReadOnlySpan<byte> bytes, int? target = null)
    {
        _binary.Position = _binary.Length;
        Align(_binary, 0);
        var view = new JsonObject { ["buffer"] = 0, ["byteOffset"] = checked((int)_binary.Length), ["byteLength"] = bytes.Length };
        if (target is int kind) view["target"] = kind;
        _binary.Write(bytes);
        Views.Add(view);
        return Views.Count - 1;
    }

    /// <summary>Appends a float accessor of VEC2 or VEC4 rows; use SetVectors for VEC3, which needs bounds.</summary>
    internal int AppendFloats(ReadOnlySpan<float> values, string type)
    {
        var bytes = new byte[values.Length * 4];
        for (var i = 0; i < values.Length; i++) BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * 4), values[i]);
        return AppendAccessor(AppendView(bytes, 34962), 5126, values.Length / Components(type), type);
    }

    /// <summary>Appends unsigned 16-bit rows: SCALAR triangle indices or VEC4 joints.</summary>
    internal int AppendUShorts(ReadOnlySpan<ushort> values, string type)
    {
        var bytes = new byte[values.Length * 2];
        for (var i = 0; i < values.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * 2), values[i]);
        return AppendAccessor(AppendView(bytes, type == "SCALAR" ? 34963 : 34962), 5123, values.Length / Components(type), type);
    }

    /// <summary>Embeds an encoded image file and returns the index of a texture that samples it with mipmaps.</summary>
    internal int AppendTexture(string path, string name) => AppendTexture(File.ReadAllBytes(path), name,
        Path.GetExtension(path).ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".jpg" or ".jpeg" => "image/jpeg",
            _ => throw new InvalidDataException("Textures are embedded as PNG or JPEG.")
        }, repeat: false);

    /// <summary>Embeds an encoded image. A repeating texture tiles; otherwise it is clamped at the atlas border.</summary>
    internal int AppendTexture(ReadOnlySpan<byte> image, string name, string mime, bool repeat)
    {
        var images = List("images");
        images.Add(new JsonObject { ["name"] = name, ["mimeType"] = mime, ["bufferView"] = AppendView(image) });
        var samplers = List("samplers");
        var wrap = repeat ? 10497 : 33071;
        // Linear filtering with mipmaps.
        samplers.Add(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = wrap, ["wrapT"] = wrap });
        var textures = List("textures");
        textures.Add(new JsonObject { ["source"] = images.Count - 1, ["sampler"] = samplers.Count - 1 });
        return textures.Count - 1;
    }

    /// <summary>
    /// Moves the accessor appended last into an existing slot and returns that slot, so the meshes that
    /// name the slot read the new data and the old data is left for Compact to drop.
    /// </summary>
    internal int Replace(int slot, int appended)
    {
        if (appended != Accessors.Count - 1) throw new InvalidOperationException("Only the last accessor can be moved.");
        var accessor = Accessors[appended]!;
        Accessors.RemoveAt(appended);
        Accessors[slot] = accessor;
        return slot;
    }

    internal JsonArray List(string name)
    {
        if (Metadata[name] is not JsonArray list) Metadata[name] = list = [];
        return list;
    }

    private int AppendAccessor(int view, int component, int count, string type)
    {
        Accessors.Add(new JsonObject { ["bufferView"] = view, ["componentType"] = component, ["count"] = count, ["type"] = type });
        return Accessors.Count - 1;
    }

    private static int Components(string type) => type switch
    {
        "SCALAR" => 1,
        "VEC2" => 2,
        "VEC4" => 4,
        _ => throw new InvalidDataException($"Unsupported accessor type {type}.")
    };
}
