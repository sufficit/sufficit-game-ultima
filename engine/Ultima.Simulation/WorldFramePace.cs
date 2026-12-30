namespace Ultima.Terrain;

/// <summary>
/// The intervals between the last frames the scene advanced, and the one 95% of them stay within. Adding a frame
/// reserves no memory; the percentile sorts into a buffer kept for it.
/// </summary>
internal sealed class WorldFramePace(int window = WorldFramePace.DefaultWindow)
{
    /// <summary>Ten seconds at 60 Hz.</summary>
    internal const int DefaultWindow = 600;

    /// <summary>The longest step the world advances in one frame, in seconds: after a pause it slows down instead of jumping.</summary>
    internal const double LongestStep = .05;

    /// <summary>The seconds the world advances for a frame that took <paramref name="delta"/> seconds.</summary>
    internal static double Step(double delta) => Math.Clamp(delta, 0, LongestStep);

    private readonly double[] _intervals = new double[window];
    private readonly double[] _sorted = new double[window];
    private int _next;

    /// <summary>How many intervals the percentile covers.</summary>
    internal int Count { get; private set; }

    /// <summary>Every interval recorded since the scene started, past the window as well.</summary>
    internal long Total { get; private set; }

    /// <summary>Records the milliseconds since the previous frame; the oldest interval leaves a full window.</summary>
    internal void Add(double milliseconds)
    {
        if (!double.IsFinite(milliseconds) || milliseconds < 0) return;
        _intervals[_next] = milliseconds;
        Total++;
        _next = (_next + 1) % _intervals.Length;
        if (Count < _intervals.Length) Count++;
    }

    /// <summary>The interval 95% of the frames stay within (nearest rank), NaN before the first one.</summary>
    internal double P95()
    {
        if (Count == 0) return double.NaN;
        Array.Copy(_intervals, _sorted, Count);
        Array.Sort(_sorted, 0, Count);
        return _sorted[(Count * 95 + 99) / 100 - 1];
    }
}
