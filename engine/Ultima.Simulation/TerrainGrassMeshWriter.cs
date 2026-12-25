using System.Runtime.InteropServices;

namespace Ultima.Terrain;

// Writes grass ribbons for TerrainGrassModel into flat float and index arrays.
internal sealed class TerrainGrassMeshWriter(int maxVertices, int maxIndices)
{
    private readonly float[] _positions = new float[maxVertices * 3];
    private readonly float[] _normals = new float[maxVertices * 3];
    private readonly float[] _colors = new float[maxVertices * 4];
    private readonly float[] _roots = new float[maxVertices * 3];
    private readonly ushort[] _indices = new ushort[maxIndices];
    private int _vertex, _index;

    internal int Vertices => _vertex;

    internal int Indices => _index;

    internal void Leaf(double x, double y, double z, double length, double yaw, double spread, double width, double hue,
        double shade, double[] strip, double dry, bool far, Func<double, double, double>? groundAt)
    {
        if (groundAt is not null) y = groundAt(x, z) - .012;
        var first = _vertex;
        double rightX = Math.Cos(yaw), rightZ = Math.Sin(yaw);
        double forwardX = -rightZ, forwardZ = rightX;

        void Point(double fraction, double side)
        {
            var at = _vertex * 3;
            var edge = (far ? width : Math.Min(width, .009)) * (1 - fraction * .82) * side;
            var horizontal = Math.Min(length, .12) * spread * fraction * fraction;
            _positions[at] = (float)(x + forwardX * horizontal + rightX * edge);
            _positions[at + 1] = (float)(y + Math.Min(length, .10) * fraction * (1 - spread * fraction * fraction * .18));
            _positions[at + 2] = (float)(z + forwardZ * horizontal + rightZ * edge);
            // Smooth upward-facing normals retain illumination on very narrow ribbons.
            var normalRise = .91 + fraction * .32;
            var tilt = .43 - fraction * .15;
            var norm = Math.Sqrt(normalRise * normalRise + tilt * tilt);
            _normals[at] = (float)(-forwardX * tilt / norm);
            _normals[at + 1] = (float)(normalRise / norm);
            _normals[at + 2] = (float)(-forwardZ * tilt / norm);
            _roots[at] = (float)x;
            _roots[at + 1] = (float)y;
            _roots[at + 2] = (float)z;
            var tint = shade * (.72 + fraction * .28);
            var color = _vertex * 4;
            _colors[color] = (float)((.34 + hue * .06 + .04 * fraction + .07 * dry) * tint);
            _colors[color + 1] = (float)((.45 + hue * .08 + .06 * fraction - .03 * dry) * tint);
            _colors[color + 2] = (float)((.18 + (1 - hue) * .06 + .02 * fraction) * tint);
            _colors[color + 3] = 1;
            _vertex++;
        }

        for (var j = 0; j < strip.Length - 1; j++)
        {
            Point(strip[j], -1);
            Point(strip[j], 1);
        }
        Point(1, 0);
        for (var j = 0; j < strip.Length - 2; j++)
        {
            var row = first + j * 2;
            Index(row, row + 1, row + 2);
            Index(row + 1, row + 3, row + 2);
        }
        Index(_vertex - 3, _vertex - 2, _vertex - 1);
    }

    private void Index(int a, int b, int c)
    {
        _indices[_index++] = (ushort)a;
        _indices[_index++] = (ushort)b;
        _indices[_index++] = (ushort)c;
    }

    // [vertices, indices] as uint32, then positions, normals, colours, roots as float32, then uint16 indices padded to four bytes.
    internal byte[] ToBytes()
    {
        var v = _vertex;
        var floats = v * 13;
        var indexBytes = (_index * 2 + 3) & ~3;
        var bytes = new byte[8 + floats * 4 + indexBytes];
        BitConverter.TryWriteBytes(bytes.AsSpan(0), (uint)v);
        BitConverter.TryWriteBytes(bytes.AsSpan(4), (uint)_index);
        var offset = 8;
        foreach (var (array, length) in new[] { (_positions, v * 3), (_normals, v * 3), (_colors, v * 4), (_roots, v * 3) })
        {
            MemoryMarshal.AsBytes(array.AsSpan(0, length)).CopyTo(bytes.AsSpan(offset));
            offset += length * 4;
        }
        MemoryMarshal.AsBytes(_indices.AsSpan(0, _index)).CopyTo(bytes.AsSpan(offset));
        return bytes;
    }
}
