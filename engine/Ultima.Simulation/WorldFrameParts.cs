using System.Diagnostics;

namespace Ultima.Terrain;

/// <summary>
/// How long each part of advancing a frame takes, smoothed like the renderer's C# time so that both compare. A frame is
/// Begin, then one Mark after each part; time between parts belongs to the part marked next. Reserves no memory per frame.
/// </summary>
internal sealed class WorldFrameParts(params string[] names)
{
    // The weight the renderer gives a new frame in its smoothed C# time.
    private const double Weight = .1;

    private readonly double[] _frame = new double[names.Length];
    private readonly double[] _smoothed = new double[names.Length];
    private long _stamp;

    internal IReadOnlyList<string> Names => names;

    /// <summary>Smoothed milliseconds of a part.</summary>
    internal double this[int part] => _smoothed[part];

    /// <summary>Smoothed milliseconds of every part together.</summary>
    internal double Total
    {
        get
        {
            var total = 0.0;
            foreach (var value in _smoothed) total += value;
            return total;
        }
    }

    internal void Begin() => Begin(Stopwatch.GetTimestamp());

    internal void Begin(long now)
    {
        Array.Clear(_frame);
        _stamp = now;
    }

    internal void Mark(int part) => Mark(part, Stopwatch.GetTimestamp());

    /// <summary>Gives the time since the previous mark to <paramref name="part"/>; a part may be marked more than once.</summary>
    internal void Mark(int part, long now)
    {
        _frame[part] += Stopwatch.GetElapsedTime(_stamp, now).TotalMilliseconds;
        _stamp = now;
    }

    /// <summary>Folds the frame in; a part that was not marked counts as zero.</summary>
    internal void End()
    {
        for (var part = 0; part < _frame.Length; part++) _smoothed[part] += (_frame[part] - _smoothed[part]) * Weight;
    }
}
