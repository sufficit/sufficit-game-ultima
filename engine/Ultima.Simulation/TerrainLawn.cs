using System.Runtime.InteropServices;

namespace Ultima.Terrain;

// Low lawn tiles from the prepared strip (ported from game-lawn.js): one copy per sample, turned by its yaw, with a
// seeded 5 to 10 cm height, rooted on the ground and lit by the shared terrain normal.
internal static class TerrainLawn
{
    /// <summary>
    /// Builds a tile; samples are [x, y, z, height, yaw, shade] per strip. Returns [vertices, indices, index bytes] as
    /// uint32, then positions, normals, colours (RGBA), roots and UVs as float32, then the indices (uint16 when the
    /// vertices fit, uint32 otherwise, padded to four bytes).
    /// </summary>
    internal static byte[] Build(TerrainLawnTemplate source, ReadOnlySpan<double> samples, Func<double, double, double> groundAt)
    {
        var bytes = new byte[ByteCount(source, samples.Length / 6)];
        Write(source, samples, groundAt, bytes);
        return bytes;
    }

    /// <summary>Exact size of a tile with that many strips.</summary>
    internal static int ByteCount(TerrainLawnTemplate source, int count)
    {
        var total = count * (source.Positions.Length / 3);
        var indexCount = count * source.Indices.Length;
        return 12 + total * 60 + (total > ushort.MaxValue ? indexCount * 4 : (indexCount * 2 + 3) & ~3);
    }

    /// <summary>Writes the tile over a buffer of exactly <see cref="ByteCount"/> bytes, whatever it held before.</summary>
    internal static void Write(TerrainLawnTemplate source, ReadOnlySpan<double> samples, Func<double, double, double> groundAt,
        Span<byte> bytes)
    {
        var count = samples.Length / 6;
        var vertexCount = source.Positions.Length / 3;
        var total = count * vertexCount;
        var indexCount = count * source.Indices.Length;
        var wide = total > ushort.MaxValue;
        // The index padding is the only part the loops below leave unwritten.
        bytes[^4..].Clear();
        var header = MemoryMarshal.Cast<byte, uint>(bytes[..12]);
        header[0] = (uint)total;
        header[1] = (uint)indexCount;
        header[2] = wide ? 4u : 2u;
        var attributes = MemoryMarshal.Cast<byte, float>(bytes.Slice(12, total * 60));
        var positions = attributes[..(total * 3)];
        var normals = attributes.Slice(total * 3, total * 3);
        var colors = attributes.Slice(total * 6, total * 4);
        var roots = attributes.Slice(total * 10, total * 3);
        var uvs = attributes[(total * 13)..];
        var indices = bytes[(12 + total * 60)..];
        var narrowIndices = MemoryMarshal.Cast<byte, ushort>(indices);
        var wideIndices = MemoryMarshal.Cast<byte, int>(indices);
        double scaleX = source.Scale[0], scaleY = source.Scale[1], scaleZ = source.Scale[2];
        double centerX = source.Center[0], centerZ = source.Center[2];
        var strip = source.Positions;
        var anchorWorld = new double[vertexCount * 3];
        for (var p = 0; p < count; p++)
        {
            var at = p * 6;
            double x = samples[at], z = samples[at + 2];
            var shade = (float)(.84 + samples[at + 5] * .16);
            var yaw = samples[at + 4];
            double sin = Math.Sin(yaw), cos = Math.Cos(yaw);
            // The seeded shade sample is uniform in [0.7, 1], independent of yaw.
            var height = .05 + .05 * Math.Clamp((samples[at + 5] - .7) / .3, 0, 1);
            var y = groundAt(x, z);
            var slopeX = (groundAt(x + .5, z) - y) * 2;
            var slopeZ = (groundAt(x, z + .5) - y) * 2;
            // A shared terrain normal lights the densely layered canopy without dark backsides.
            var length = Math.Sqrt(slopeX * slopeX + 1 + slopeZ * slopeZ);
            for (var i = 0; i < vertexCount; i++)
            {
                if (source.Anchors[i] != i * 3) continue;
                var origin = i * 3;
                var east = (strip[origin] - centerX) * scaleX;
                var north = (strip[origin + 2] - centerZ) * scaleZ;
                double wx = x + east * cos + north * sin, wz = z + north * cos - east * sin;
                anchorWorld[origin] = wx;
                anchorWorld[origin + 1] = groundAt(wx, wz) - .012;
                anchorWorld[origin + 2] = wz;
            }
            for (var i = 0; i < vertexCount; i++)
            {
                int j = i * 3, k = (p * vertexCount + i) * 3;
                var origin = source.Anchors[i];
                var dx = (strip[j] - strip[origin]) * scaleX;
                var dz = (strip[j + 2] - strip[origin + 2]) * scaleZ;
                var reach = .14 / Math.Max(.14, Math.Sqrt(dx * dx + dz * dz));
                var floor = anchorWorld[origin + 1];
                var rise = (strip[j + 1] - strip[origin + 1]) * scaleY * height;
                roots[k] = (float)anchorWorld[origin];
                roots[k + 2] = (float)anchorWorld[origin + 2];
                positions[k] = (float)(roots[k] + (dx * cos + dz * sin) * reach);
                positions[k + 1] = (float)(floor + rise);
                positions[k + 2] = (float)(roots[k + 2] + (dz * cos - dx * sin) * reach);
                roots[k + 1] = (float)floor;
                normals[k] = (float)(-slopeX / length);
                normals[k + 1] = (float)(1 / length);
                normals[k + 2] = (float)(-slopeZ / length);
                var color = (p * vertexCount + i) * 4;
                colors[color] = colors[color + 1] = colors[color + 2] = shade;
                colors[color + 3] = 1;
            }
            source.Uvs.AsSpan().CopyTo(uvs[(p * vertexCount * 2)..]);
            for (var i = 0; i < source.Indices.Length; i++)
            {
                var index = p * vertexCount + source.Indices[i];
                var offset = p * source.Indices.Length + i;
                if (wide) wideIndices[offset] = index;
                else narrowIndices[offset] = (ushort)index;
            }
        }
    }
}
