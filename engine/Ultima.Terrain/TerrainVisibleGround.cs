using System.Runtime.InteropServices;
using static Ultima.Terrain.TerrainSurface;

namespace Ultima.Terrain;

/// <summary>
/// Height of the terrain as drawn: the triangles of each chunk mesh the renderer shows, which differ
/// from the smooth height field between grid points. The renderer registers every mesh it applies,
/// from <see cref="TerrainMesh.Build"/> or from its cache, and forgets the chunks it disposes.
/// </summary>
internal sealed partial class TerrainVisibleGround(TerrainSurface surface) : ITerrainGround
{
    private const int Row = Cells + 1;
    private readonly Dictionary<(int X, int Z), Mesh> _meshes = [];
    // The camera and grass sample many points in the same chunk; the last lookup is kept.
    private int _lastX = int.MinValue, _lastZ = int.MinValue;
    private Mesh? _last;

    /// <summary>Registers a chunk mesh in the <see cref="TerrainMesh.Build"/> byte layout.</summary>
    internal void Remember(int cx, int cz, ReadOnlySpan<byte> bytes)
    {
        var words = MemoryMarshal.Cast<byte, uint>(bytes);
        var values = MemoryMarshal.Cast<byte, float>(bytes);
        int vertices = (int)words[0], count = (int)words[1], cellCount = (int)words[2];
        var indexStart = 3 + vertices * 8;
        var positions = values.Slice(3, vertices * 3).ToArray();
        int[]? indices = null, starts = null;
        if (cellCount != 0)
        {
            indices = MemoryMarshal.Cast<uint, int>(words.Slice(indexStart, count)).ToArray();
            starts = MemoryMarshal.Cast<uint, int>(words.Slice(indexStart + count, cellCount)).ToArray();
        }
        _meshes[(cx, cz)] = new Mesh(positions, indices, starts);
        _lastX = int.MinValue;
    }

    internal void Forget(int cx, int cz)
    {
        _meshes.Remove((cx, cz));
        _lastX = int.MinValue;
    }

    internal static (int X, int Z) ChunkAt(double x, double z)
        => ((int)Math.Floor(x / Chunk + .5), (int)Math.Floor(z / Chunk + .5));

    /// <summary>Height of the drawn surface at (x, z); the height field where no mesh is registered.</summary>
    public double Height(double x, double z)
    {
        var cx = (int)Math.Floor(x / Chunk + .5);
        var cz = (int)Math.Floor(z / Chunk + .5);
        if (cx != _lastX || cz != _lastZ)
        {
            _last = _meshes.TryGetValue((cx, cz), out var found) ? found : null;
            (_lastX, _lastZ) = (cx, cz);
        }
        if (_last is not { } mesh) return surface.Height(x, z);
        var vertices = mesh.Positions;
        var gx = Math.Clamp((x - (cx * Chunk - Chunk / 2.0)) / Step, 0, Cells);
        var gz = Math.Clamp((z - (cz * Chunk - Chunk / 2.0)) / Step, 0, Cells);
        var i = Math.Min((int)Math.Floor(gx), Cells - 1);
        var j = Math.Min((int)Math.Floor(gz), Cells - 1);
        if (mesh.Starts is { } starts && mesh.Indices is { } indices)
        {
            var cell = j * Cells + i;
            for (var index = starts[cell]; index < starts[cell + 1]; index += 3)
            {
                int a = indices[index] * 3, b = indices[index + 1] * 3, c = indices[index + 2] * 3;
                double bx = vertices[b] - vertices[c], bz = vertices[b + 2] - vertices[c + 2];
                double ax = vertices[a] - vertices[c], az = vertices[a + 2] - vertices[c + 2];
                double px = x - vertices[c], pz = z - vertices[c + 2];
                var determinant = bz * ax - bx * az;
                var u = (bz * px - bx * pz) / determinant;
                var v = (ax * pz - az * px) / determinant;
                var w = 1 - u - v;
                if (Math.Min(u, Math.Min(v, w)) >= -.00001)
                    return u * vertices[a + 1] + v * vertices[b + 1] + w * vertices[c + 1];
            }
            return surface.Height(x, z);
        }

        double fu = gx - i, fv = gz - j;
        const int stride = Row * 3;
        var p = j * stride + i * 3 + 1;
        var d = p + stride + 3;
        // The two diagonals alternate per cell, as TerrainMesh triangulates them.
        if ((i + j) % 2 != 0)
        {
            return fu + fv <= 1
                ? vertices[p] * (1 - fu - fv) + vertices[p + 3] * fu + vertices[p + stride] * fv
                : vertices[d] * (fu + fv - 1) + vertices[p + 3] * (1 - fv) + vertices[p + stride] * (1 - fu);
        }
        return fu >= fv
            ? vertices[p] * (1 - fu) + vertices[p + 3] * (fu - fv) + vertices[d] * fv
            : vertices[p] * (1 - fv) + vertices[p + stride] * (fv - fu) + vertices[d] * fu;
    }
}
