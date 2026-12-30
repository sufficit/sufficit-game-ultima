using System.Buffers.Binary;

namespace Ultima.Terrain;

/// <summary>
/// Accepts the portrait of a character from the outside data: a whole JPEG inside a data URL, no larger than
/// <see cref="MaxSide"/> on each side. The size comes from the file's own header, so nothing is decoded here.
/// </summary>
internal static class WorldCastPortrait
{
    internal const int MaxSide = 512;
    private const string Prefix = "data:image/jpeg;base64,";

    /// <summary>The bytes of the JPEG, or null when the data is not an acceptable portrait.</summary>
    internal static byte[]? Read(string? data)
    {
        if (data is null || !data.StartsWith(Prefix, StringComparison.Ordinal)) return null;
        var bytes = new byte[(data.Length - Prefix.Length) / 4 * 3];
        if (!Convert.TryFromBase64Chars(data.AsSpan(Prefix.Length), bytes, out var length)) return null;
        var image = bytes.AsSpan(0, length);
        if (image.Length < 12 || image[0] != 0xff || image[1] != 0xd8 || image[^2] != 0xff || image[^1] != 0xd9) return null;
        return Fits(image) ? image.ToArray() : null;
    }

    // Walks the JPEG segments up to the first frame header, which holds the height and the width.
    private static bool Fits(ReadOnlySpan<byte> image)
    {
        for (var offset = 2; offset + 9 <= image.Length && image[offset] == 0xff;)
        {
            var marker = image[offset + 1];
            if (marker == 0xff) { offset++; continue; }
            if (marker == 0xda) break;
            var segment = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 2)..]);
            if (segment < 2 || offset + 2 + segment > image.Length) break;
            if (marker is 0xc0 or 0xc1 or 0xc2 && segment >= 8)
            {
                var height = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 5)..]);
                var width = BinaryPrimitives.ReadUInt16BigEndian(image[(offset + 7)..]);
                return width is > 0 and <= MaxSide && height is > 0 and <= MaxSide;
            }
            offset += 2 + segment;
        }
        return false;
    }
}
