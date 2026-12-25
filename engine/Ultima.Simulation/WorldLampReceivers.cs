namespace Ultima.Terrain;

// Which meshes each garden lamp lights (moved from game-placements.js). Lamps sit in a 16 m grid of cells; a mesh takes
// the closest lamps whose 7 m range reaches its bounding box: up to six for terrain chunks, which span several lamp
// footprints, and two for other meshes, so they stay within the default shader light budget with the sun and sky.
internal sealed class WorldLampReceivers
{
    internal const double Range = 7;
    internal const double CellSize = 16;
    internal const int GroundLimit = 6;
    internal const int OtherLimit = 2;
    // The light sits 0.17 m above the pole top.
    private const double GlobeOffset = .17;

    private readonly Dictionary<(int X, int Z), List<int>> _cells = [];
    private double[] _positions = [];
    private double _minX, _minZ, _maxX, _maxZ;

    internal int Count => _positions.Length / 3;

    /// <summary>
    /// Lays out the lamps ([x, y, z, pole height, scale y] each) and returns their light positions ([x, y, z] each).
    /// </summary>
    internal double[] SetLamps(ReadOnlySpan<double> lamps)
    {
        _cells.Clear();
        (_minX, _minZ, _maxX, _maxZ) = (double.PositiveInfinity, double.PositiveInfinity, double.NegativeInfinity, double.NegativeInfinity);
        var count = lamps.Length / 5;
        _positions = new double[count * 3];
        for (var i = 0; i < count; i++)
        {
            double x = lamps[i * 5], y = lamps[i * 5 + 1], z = lamps[i * 5 + 2];
            _positions[i * 3] = x;
            _positions[i * 3 + 1] = y + (lamps[i * 5 + 3] + GlobeOffset) * lamps[i * 5 + 4];
            _positions[i * 3 + 2] = z;
            _minX = Math.Min(_minX, x - Range);
            _minZ = Math.Min(_minZ, z - Range);
            _maxX = Math.Max(_maxX, x + Range);
            _maxZ = Math.Max(_maxZ, z + Range);
            foreach (var cell in Cells(x - Range, z - Range, x + Range, z + Range))
            {
                if (!_cells.TryGetValue(cell, out var list)) _cells[cell] = list = [];
                list.Add(i);
            }
        }
        return _positions;
    }

    /// <summary>
    /// Assigns lamps to meshes ([min x, min z, max x, max z, is ground] each, in scene order). Returns [mesh, lamp] pairs,
    /// mesh by mesh and closest lamp first, which is the order the lights list their receivers in.
    /// </summary>
    internal int[] Assign(ReadOnlySpan<double> meshes)
    {
        var pairs = new List<int>();
        if (_cells.Count == 0) return [];
        var lamps = new List<int>();
        var seen = new HashSet<int>();
        var candidates = new List<(double Distance, int Order, int Lamp)>();
        for (var m = 0; m + 4 < meshes.Length; m += 5)
        {
            double minX = meshes[m], minZ = meshes[m + 1], maxX = meshes[m + 2], maxZ = meshes[m + 3];
            double clipMinX = Math.Max(minX, _minX), clipMinZ = Math.Max(minZ, _minZ);
            double clipMaxX = Math.Min(maxX, _maxX), clipMaxZ = Math.Min(maxZ, _maxZ);
            if (!(clipMinX <= clipMaxX && clipMinZ <= clipMaxZ)) continue;
            lamps.Clear();
            seen.Clear();
            foreach (var cell in Cells(clipMinX, clipMinZ, clipMaxX, clipMaxZ))
                if (_cells.TryGetValue(cell, out var list))
                    foreach (var lamp in list)
                        if (seen.Add(lamp)) lamps.Add(lamp);
            if (lamps.Count == 0) continue;
            double centerX = (minX + maxX) / 2, centerZ = (minZ + maxZ) / 2;
            candidates.Clear();
            foreach (var lamp in lamps)
            {
                double x = _positions[lamp * 3], z = _positions[lamp * 3 + 2];
                var dx = Math.Max(Math.Max(minX - x, 0), x - maxX);
                var dz = Math.Max(Math.Max(minZ - z, 0), z - maxZ);
                if (dx * dx + dz * dz >= Range * Range) continue;
                candidates.Add(((x - centerX) * (x - centerX) + (z - centerZ) * (z - centerZ), candidates.Count, lamp));
            }
            if (candidates.Count == 0) continue;
            // Stable by discovery order on equal distances, as the browser sort was.
            candidates.Sort((a, b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Order.CompareTo(b.Order));
            var limit = meshes[m + 4] != 0 ? GroundLimit : OtherLimit;
            for (var i = 0; i < Math.Min(limit, candidates.Count); i++)
            {
                pairs.Add(m / 5);
                pairs.Add(candidates[i].Lamp);
            }
        }
        return [.. pairs];
    }

    private static IEnumerable<(int X, int Z)> Cells(double minX, double minZ, double maxX, double maxZ)
    {
        for (var x = (int)Math.Floor(minX / CellSize); x <= (int)Math.Floor(maxX / CellSize); x++)
            for (var z = (int)Math.Floor(minZ / CellSize); z <= (int)Math.Floor(maxZ / CellSize); z++)
                yield return (x, z);
    }
}
