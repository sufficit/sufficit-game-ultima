namespace Ultima.Terrain;

/// <summary>
/// The dust a pushed load raises: a little behind it while it slides and a burst ahead of it when it hits something.
/// Rain and wet ground hold the dust; grass lets less through. Any view can draw the puffs.
/// </summary>
internal sealed class WorldDragDust(Random? random = null)
{
    internal const int SlidePuffs = 2, BurstPuffs = 8;
    private const double DriestHeld = .32, WindShare = .44, GrassShare = .4, Lift = .05;
    private readonly Random _random = random ?? Random.Shared;
    private readonly double[] _puffs = new double[BurstPuffs * 6];

    /// <summary>
    /// The puffs raised now, as x, y, z and the velocity dx, dy, dz of each; valid until the next call.
    /// <paramref name="direction"/> is the travel, or for a burst the way from the player to the load;
    /// <paramref name="dry"/> goes from 0 (soaked) to 1, <paramref name="height"/> gives the drawn ground at x, z and
    /// <paramref name="dirt"/> the dirt share at x, y, z.
    /// </summary>
    internal ReadOnlySpan<double> Raise(PlayerDrag load, WorldDrag.Point direction, bool burst, double dry,
        (double East, double North) wind, Func<double, double, double> height, Func<double, double, double, double> dirt)
    {
        if (dry < DriestHeld) return [];
        var toward = burst ? direction * -1 : direction;
        var (count, push, rise) = burst ? (BurstPuffs, .7, .42) : (SlidePuffs, .25, .22);
        var filled = 0;
        for (var i = 0; i < count; i++)
        {
            var edge = WorldDragFeel.Edge(load, _random.NextDouble(), toward);
            double x = load.X + edge.X, z = load.Z + edge.Z, y = height(x, z);
            if (_random.NextDouble() > dry * Math.Max(GrassShare, dirt(x, y, z))) continue;
            var length = Math.Max(.05, double.Hypot(edge.X, edge.Z));
            _puffs[filled++] = x;
            _puffs[filled++] = y + Lift;
            _puffs[filled++] = z;
            _puffs[filled++] = wind.East * WindShare + edge.X / length * push;
            _puffs[filled++] = rise;
            _puffs[filled++] = wind.North * WindShare + edge.Z / length * push;
        }
        return _puffs.AsSpan(0, filled);
    }
}
