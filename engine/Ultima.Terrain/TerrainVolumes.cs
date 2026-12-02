using System.Numerics;

namespace Ultima.Terrain;

internal sealed partial class TerrainVolumes(TerrainSurface surface)
{
    private readonly List<Tunnel> _tunnels = [];

    // Grass roots repeatedly query the same chunk. Callers only enumerate this snapshot.
    private (int X, int Z) _lastChunk;
    private Tunnel[]? _lastTunnels;

    internal void Set(double[] values)
    {
        _lastTunnels = null;
        _tunnels.Clear();
        for (var i = 0; i + 2 <= values.Length;)
        {
            var radius = (float)values[i++];
            var count = (int)values[i++];
            if (radius is < 1.5f or > 3f || count is < 2 or > 8 || i + count * 3 > values.Length) break;
            var points = new Vector3[count];
            for (var j = 0; j < count; j++)
                points[j] = new((float)values[i++], (float)values[i++], (float)values[i++]);
            _tunnels.Add(new(points, radius));
        }
    }

    internal Tunnel[] InChunk(int cx, int cz)
    {
        if (_tunnels.Count == 0) return [];
        if (_lastTunnels is not null && _lastChunk == (cx, cz)) return _lastTunnels;
        var x = cx * TerrainSurface.Chunk;
        var z = cz * TerrainSurface.Chunk;
        const double half = TerrainSurface.Chunk / 2;
        _lastChunk = (cx, cz);
        return _lastTunnels = _tunnels.Where(tunnel => tunnel.Intersects(x - half, z - half, x + half, z + half)).ToArray();
    }

    internal double VoidDistance(double x, double y, double z, IReadOnlyList<Tunnel>? tunnels = null)
    {
        var distance = double.PositiveInfinity;
        var candidates = tunnels ?? _tunnels;
        for (var i = 0; i < candidates.Count; i++)
        {
            var tunnel = candidates[i];
            if (y < tunnel.MinY || y > tunnel.MaxY || !tunnel.Intersects(x, z, x, z)) continue;
            distance = Math.Min(distance, tunnel.Distance(x, y, z));
        }
        return distance;
    }

    internal bool Near(double x, double z) => Intersects(x, z, x, z);

    private bool Intersects(double minX, double minZ, double maxX, double maxZ)
    {
        foreach (var tunnel in _tunnels)
            if (tunnel.Intersects(minX, minZ, maxX, maxZ)) return true;
        return false;
    }

    internal bool Blocks(double x, double y, double z, double clearance)
        => surface.Height(x, z) - y > -clearance && VoidDistance(x, y, z) > -clearance;

    // Uma amostra por 25 cm. Zero delega a decisão à malha visível.
    // Um indica espaço livre perto de túnel. Dois indica volume sólido.
    internal byte[] TraceCamera(double x, double y, double z, double dx, double dy, double dz,
        double distance, double clearance)
    {
        var endX = x + dx * distance;
        var endZ = z + dz * distance;
        if (!Intersects(Math.Min(x, endX), Math.Min(z, endZ), Math.Max(x, endX), Math.Max(z, endZ)))
            return [];

        var samples = new byte[(int)Math.Ceiling(distance / 0.25)];
        for (var i = 0; i < samples.Length; i++)
        {
            var t = Math.Min((i + 1) * 0.25, distance);
            var sampleX = x + dx * t;
            var sampleZ = z + dz * t;
            if (!Near(sampleX, sampleZ)) continue;
            samples[i] = 1;
            if (!Blocks(sampleX, y + dy * t, sampleZ, clearance)) continue;
            samples[i] = 2;
            break;
        }
        return samples;
    }

    internal double Floor(double x, double z, double foot, double reach)
    {
        var surfaceY = surface.Height(x, z);
        if (!Near(x, z)) return surfaceY;
        var start = Math.Min(surfaceY + 0.01, foot + reach);
        var wasAir = !Solid(start);
        for (var y = start - 0.1; y >= start - 14; y -= 0.1)
        {
            var solid = Solid(y);
            if (!wasAir && !solid) wasAir = true;
            else if (wasAir && solid)
            {
                var low = y;
                var high = y + 0.1;
                for (var step = 0; step < 6; step++)
                {
                    var mid = (low + high) * 0.5;
                    if (Solid(mid)) low = mid;
                    else high = mid;
                }
                return (low + high) * 0.5;
            }
        }
        return surfaceY;

        bool Solid(double y) => surfaceY - y > 0 && VoidDistance(x, y, z) > 0;
    }
}
