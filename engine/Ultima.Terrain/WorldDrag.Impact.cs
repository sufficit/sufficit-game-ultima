namespace Ultima.Terrain;

internal static partial class WorldDrag
{
    // Horizontal coordinates in metres. The contacted footprint is an oriented rectangle.
    internal readonly record struct Point(double X, double Z)
    {
        public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Z + b.Z);
        public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Z - b.Z);
        public static Point operator *(Point a, double k) => new(a.X * k, a.Z * k);
        internal Point Rotate(double yaw)
        {
            var (s, c) = Math.SinCos(yaw);
            return new(X * c + Z * s, Z * c - X * s);
        }
    }

    internal readonly record struct Impact(Point Contact, Point Center, Point Player, double Turn, bool Hit);

    // Clip each edge of the load to the obstacle. At first touch the intersection is
    // a point or a segment. Use its support nearest the applied force's line of action.
    internal static Impact Pivot(Point center, double yaw, Point player, Point grip, Point step,
        double bottom, double top, double hx, double hz, ReadOnlySpan<double> obstacles)
    {
        var miss = new Impact(default, center, player, 0, false);
        var distance = double.Hypot(step.X, step.Z);
        if (distance < 1e-8) return miss;
        var direction = step * (1 / distance);
        var low = 0d;
        var high = 1d;
        for (var iteration = 0; iteration < 18; iteration++)
        {
            var mid = (low + high) * .5;
            var next = center + step * mid;
            if (Clear(center.X, center.Z, next.X, next.Z, bottom, top, yaw, hx, hz, obstacles)) low = mid;
            else high = mid;
        }

        var touching = center + step * high;
        var u = new Point(hx, 0).Rotate(yaw);
        var v = new Point(0, hz).Rotate(yaw);
        Span<Point> corners = [touching-u-v, touching+u-v, touching+u+v, touching-u+v];
        var left = double.PositiveInfinity;
        var right = double.NegativeInfinity;
        Point first = default, last = default;
        for (var i = 0; i + WorldCarry.ObstacleStride <= obstacles.Length; i += WorldCarry.ObstacleStride)
        {
            var box = obstacles[i..];
            if (top <= box[4] || bottom + .035 >= box[5]) continue;
            var penetration = Penetration(touching.X, touching.Z, yaw, hx, hz, box);
            if (penetration < 0 || penetration < Penetration(center.X, center.Z, yaw, hx, hz, box) - 1e-8) continue;
            for (var j = 0; j < 4; j++)
            {
                var start = corners[j];
                var edge = corners[(j + 1) % 4] - start;
                double enter = 0, exit = 1;
                if (!Clip(start.X, edge.X, box[0], box[1], ref enter, ref exit) ||
                    !Clip(start.Z, edge.Z, box[2], box[3], ref enter, ref exit)) continue;
                Add(start + edge * enter);
                Add(start + edge * exit);
            }
        }
        if (right < left) return miss;
        var contact = right == left ? first : first + (last - first) * Math.Clamp(-left / (right - left), 0, 1);
        var blocked = new Impact(contact, center, player, 0, true);
        var lever = grip + step * low - contact;
        // Tangential projection of the remaining hand displacement around the support.
        var torque = lever.Z * direction.X - lever.X * direction.Z;
        if (Math.Abs(torque) < .01) return blocked;
        var turn = Math.Clamp(torque * distance * (1 - low) / Math.Max(.0225, lever.X * lever.X + lever.Z * lever.Z), -.08, .08);
        var travel = Math.Max(0, low - 1e-6 / distance);
        var startCenter = center + step * travel;
        Point nextCenter = default;
        for (var j = 1; j <= 4; j++)
        {
            nextCenter = contact + (startCenter - contact).Rotate(turn * j / 4);
            if (!ClearTurn(center.X, center.Z, yaw, nextCenter.X, nextCenter.Z, yaw + turn * j / 4,
                bottom, top, hx, hz, obstacles)) return blocked;
        }
        return new(contact, nextCenter, contact + (player + step * travel - contact).Rotate(turn), turn, true);

        void Add(Point point)
        {
            var relative = point - grip;
            var lateral = relative.X * direction.Z - relative.Z * direction.X;
            if (lateral < left) (left, first) = (lateral, point);
            if (lateral > right) (right, last) = (lateral, point);
        }
    }

    private static bool Clip(double origin, double delta, double min, double max, ref double enter, ref double exit)
    {
        if (Math.Abs(delta) < 1e-12) return origin >= min && origin <= max;
        var a = (min - origin) / delta;
        var b = (max - origin) / delta;
        enter = Math.Max(enter, Math.Min(a, b));
        exit = Math.Min(exit, Math.Max(a, b));
        return enter <= exit;
    }
}
