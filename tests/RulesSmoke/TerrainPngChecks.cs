using System.Buffers.Binary;
using System.IO.Compression;
using Ultima.Terrain;

internal static class TerrainPngChecks
{
    internal static void Run(Action<string, bool> check)
    {
        byte[] pixels = [255, 0, 0, 255, 0, 255, 0, 128, 0, 0, 255, 255, 10, 20, 30, 40];
        var png = TerrainPng.Encode(pixels, 2, 2);
        var width = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16));
        var height = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20));
        var dataLength = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(33));
        using var inflated = new MemoryStream();
        using (var zlib = new ZLibStream(new MemoryStream(png, 41, dataLength), CompressionMode.Decompress))
            zlib.CopyTo(inflated);
        byte[] rows = [0, .. pixels[..8], 0, .. pixels[8..]];
        check("The palette PNG has the signature, an RGBA header and unfiltered rows that inflate to the pixels",
            png.AsSpan(0, 8).SequenceEqual((byte[])[137, 80, 78, 71, 13, 10, 26, 10]) && width == 2 && height == 2 &&
            png[24] == 8 && png[25] == 6 && "IDAT"u8.SequenceEqual(png.AsSpan(37, 4)) && inflated.ToArray().SequenceEqual(rows) &&
            "IEND"u8.SequenceEqual(png.AsSpan(png.Length - 8, 4)));
        // The CRC of an empty IEND chunk is fixed by the PNG specification.
        check("PNG chunks carry the standard CRC", BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(png.Length - 4)) == 0xAE426082);
    }
}
