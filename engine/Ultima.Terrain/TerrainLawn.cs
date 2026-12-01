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
        var count = samples.Length / 6;
        var vertexCount = source.Positions.Length / 3;
        var total = count * vertexCount;
        var positions = new float[total * 3];
        var roots = new float[total * 3];
        var normals = new float[total * 3];
        var uvs = new float[total * 2];
        var colors = new float[total * 4];
        Array.Fill(colors, 1f);
        var indices = new int[count * source.Indices.Length];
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
            }
            source.Uvs.CopyTo(uvs, p * vertexCount * 2);
            for (var i = 0; i < source.Indices.Length; i++) indices[p * source.Indices.Length + i] = p * vertexCount + source.Indices[i];
        }
        return Pack(total, positions, normals, colors, roots, uvs, indices);
    }

    private static byte[] Pack(int vertices, float[] positions, float[] normals, float[] colors, float[] roots, float[] uvs, int[] indices)
    {
        var wide = vertices > 65535;
        var indexBytes = wide ? indices.Length * 4 : (indices.Length * 2 + 3) & ~3;
        var floats = positions.Length + normals.Length + colors.Length + roots.Length + uvs.Length;
        var bytes = new byte[12 + floats * 4 + indexBytes];
        BitConverter.TryWriteBytes(bytes.AsSpan(0), (uint)vertices);
        BitConverter.TryWriteBytes(bytes.AsSpan(4), (uint)indices.Length);
        BitConverter.TryWriteBytes(bytes.AsSpan(8), wide ? 4u : 2u);
        var offset = 12;
        foreach (var array in new[] { positions, normals, colors, roots, uvs })
        {
            MemoryMarshal.AsBytes(array.AsSpan()).CopyTo(bytes.AsSpan(offset));
            offset += array.Length * 4;
        }
        if (wide) MemoryMarshal.AsBytes(indices.AsSpan()).CopyTo(bytes.AsSpan(offset));
        else for (var i = 0; i < indices.Length; i++) BitConverter.TryWriteBytes(bytes.AsSpan(offset + i * 2), (ushort)indices[i]);
        return bytes;
    }
}
