namespace Ultima.Terrain;

/// <summary>
/// Walkable grid of an authored scene, for characters the engine moves itself. A cell is closed when a solid
/// box at body height comes within a body radius of it. Paths run over open cells and are then shortened to
/// the straight stretches a person would walk.
/// </summary>
internal sealed class WorldSceneNavigation
{
    private const double Cell = .25, Radius = .30, Low = .25, High = 1.55;
    private readonly double _minX, _minZ;
    private readonly int _columns, _rows;
    private readonly bool[] _closed;

    /// <summary>Bounds are min X, max X, min Z, max Z; each box is min X, max X, min Y, max Y, min Z, max Z.</summary>
    internal WorldSceneNavigation(ReadOnlySpan<double> bounds, ReadOnlySpan<double> boxes)
    {
        (_minX, _minZ) = (bounds[0], bounds[2]);
        _columns = Math.Max(1, (int)Math.Ceiling((bounds[1] - bounds[0]) / Cell));
        _rows = Math.Max(1, (int)Math.Ceiling((bounds[3] - bounds[2]) / Cell));
        _closed = new bool[_columns * _rows];
        for (var i = 0; i + 6 <= boxes.Length; i += 6)
        {
            if (boxes[i + 3] < Low || boxes[i + 2] > High) continue;
            int fromColumn = Column(boxes[i] - Radius), toColumn = Column(boxes[i + 1] + Radius);
            int fromRow = Row(boxes[i + 4] - Radius), toRow = Row(boxes[i + 5] + Radius);
            for (var row = fromRow; row <= toRow; row++)
                for (var column = fromColumn; column <= toColumn; column++)
                {
                    var (x, z) = Centre(column, row);
                    if (x >= boxes[i] - Radius && x <= boxes[i + 1] + Radius && z >= boxes[i + 4] - Radius && z <= boxes[i + 5] + Radius)
                        _closed[row * _columns + column] = true;
                }
        }
    }

    internal bool Open(double x, double z) => !_closed[Row(z) * _columns + Column(x)];

    /// <summary>Corner points from one place to another as x, z pairs, ending at the goal or the open cell nearest it.</summary>
    internal double[] Path(double fromX, double fromZ, double toX, double toZ)
    {
        int start = Nearest(fromX, fromZ), goal = Nearest(toX, toZ);
        if (start < 0 || goal < 0) return [toX, toZ];
        var cells = Search(start, goal);
        if (cells.Count == 0) return [toX, toZ];
        var points = cells.Select(cell => Centre(cell % _columns, cell / _columns)).ToList();
        if (Open(toX, toZ)) points[^1] = (toX, toZ);
        // Keep a corner only where the straight line to the next kept point would cross a closed cell.
        var kept = new List<(double X, double Z)> { (fromX, fromZ) };
        for (var next = 1; next < points.Count; next++)
            if (next == points.Count - 1 || !Clear(kept[^1], points[next + 1])) kept.Add(points[next]);
        return kept.Skip(1).SelectMany(point => new[] { point.X, point.Z }).ToArray();
    }

    private List<int> Search(int start, int goal)
    {
        var cost = new Dictionary<int, double> { [start] = 0 };
        var from = new Dictionary<int, int>();
        var queue = new PriorityQueue<int, double>();
        queue.Enqueue(start, 0);
        while (queue.TryDequeue(out var cell, out _))
        {
            if (cell == goal) break;
            int column = cell % _columns, row = cell / _columns;
            for (var dz = -1; dz <= 1; dz++)
                for (var dx = -1; dx <= 1; dx++)
                {
                    int c = column + dx, r = row + dz;
                    if ((dx == 0 && dz == 0) || c < 0 || r < 0 || c >= _columns || r >= _rows || _closed[r * _columns + c]) continue;
                    // A diagonal step needs both of its sides open: no cutting a corner of furniture.
                    if (dx != 0 && dz != 0 && (_closed[row * _columns + c] || _closed[r * _columns + column])) continue;
                    var next = r * _columns + c;
                    var total = cost[cell] + (dx != 0 && dz != 0 ? Math.Sqrt(2) : 1);
                    if (cost.TryGetValue(next, out var known) && known <= total) continue;
                    cost[next] = total;
                    from[next] = cell;
                    queue.Enqueue(next, total + double.Hypot(c - goal % _columns, r - goal / _columns));
                }
        }
        var path = new List<int>();
        if (start != goal && !from.ContainsKey(goal)) return path;
        for (var cell = goal; ; cell = from[cell])
        {
            path.Add(cell);
            if (cell == start) break;
        }
        path.Reverse();
        return path;
    }

    private bool Clear((double X, double Z) a, (double X, double Z) b)
    {
        var steps = Math.Max(1, (int)Math.Ceiling(double.Hypot(b.X - a.X, b.Z - a.Z) / (Cell * .5)));
        for (var step = 0; step <= steps; step++)
            if (!Open(a.X + (b.X - a.X) * step / steps, a.Z + (b.Z - a.Z) * step / steps)) return false;
        return true;
    }

    // The open cell nearest a point, searched in growing rings; -1 when the scene has none in reach.
    private int Nearest(double x, double z)
    {
        int column = Column(x), row = Row(z);
        for (var ring = 0; ring <= 12; ring++)
        {
            var best = -1;
            var bestDistance = double.PositiveInfinity;
            for (var r = Math.Max(0, row - ring); r <= Math.Min(_rows - 1, row + ring); r++)
                for (var c = Math.Max(0, column - ring); c <= Math.Min(_columns - 1, column + ring); c++)
                {
                    if (_closed[r * _columns + c] || Math.Max(Math.Abs(c - column), Math.Abs(r - row)) != ring) continue;
                    var (cx, cz) = Centre(c, r);
                    var distance = double.Hypot(cx - x, cz - z);
                    if (distance < bestDistance) (best, bestDistance) = (r * _columns + c, distance);
                }
            if (best >= 0) return best;
        }
        return -1;
    }

    private int Column(double x) => Math.Clamp((int)Math.Floor((x - _minX) / Cell), 0, _columns - 1);

    private int Row(double z) => Math.Clamp((int)Math.Floor((z - _minZ) / Cell), 0, _rows - 1);

    private (double X, double Z) Centre(int column, int row) => (_minX + (column + .5) * Cell, _minZ + (row + .5) * Cell);
}
