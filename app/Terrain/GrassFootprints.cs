namespace Ultima.Terrain;

/// <summary>Temporary foot pressure on a 128 × 128 world-aligned grid, with 0.16 m cells.</summary>
internal sealed class GrassFootprints
{
    internal const int Side = 128;
    internal const double Cell = 0.16;
    private readonly Dictionary<(int X, int Z), double> _pressure = [];
    private readonly List<(int X, int Z)> _expired = [];
    private readonly byte[] _pixels = new byte[Side * Side];

    internal byte[] Update(int originX, int originZ, double elapsed, double wetness,
        double[] feet, Func<double, double, double> groundHeight)
    {
        var recovery = Math.Max(0, elapsed) / (1.6 + 4.4 * Math.Clamp(wetness, 0, 1));
        foreach (var (key, previous) in _pressure)
        {
            var pressure = previous - recovery;
            if (pressure <= 0 || !Contains(key.X, key.Z, originX, originZ))
                _expired.Add(key);
            else
                _pressure[key] = pressure;
        }
        foreach (var key in _expired) _pressure.Remove(key);
        _expired.Clear();

        // Contacts are [world shoe X, sole Y, shoe Z, forward X, forward Z].
        for (var i = 0; i + 4 < feet.Length; i += 5)
        {
            var x = feet[i];
            var z = feet[i + 2];
            var gap = feet[i + 1] - groundHeight(x, z);
            if (gap is < -0.09 or > 0.075) continue;
            var support = 1 - Math.Clamp((gap - 0.035) / 0.04, 0, 1);
            var forwardX = feet[i + 3];
            var forwardZ = feet[i + 4];
            var centerX = (int)Math.Floor(x / Cell);
            var centerZ = (int)Math.Floor(z / Cell);
            for (var dz = -2; dz <= 2; dz++)
            for (var dx = -2; dx <= 2; dx++)
            {
                var cellX = centerX + dx;
                var cellZ = centerZ + dz;
                if (!Contains(cellX, cellZ, originX, originZ)) continue;
                var east = ((cellX + 0.5) * Cell - x);
                var north = ((cellZ + 0.5) * Cell - z);
                var along = (east * forwardX + north * forwardZ) / 0.31;
                var across = (east * forwardZ - north * forwardX) / 0.23;
                var load = support * Math.Clamp((1 - along * along - across * across) * 1.7, 0, 1);
                var key = (cellX, cellZ);
                if (load > _pressure.GetValueOrDefault(key)) _pressure[key] = load;
            }
        }

        Array.Clear(_pixels);
        foreach (var (key, pressure) in _pressure)
            _pixels[(key.Z - originZ) * Side + key.X - originX] = (byte)Math.Round(255 * pressure);
        return _pixels;
    }

    private static bool Contains(int x, int z, int originX, int originZ) =>
        x >= originX && x < originX + Side && z >= originZ && z < originZ + Side;
}
