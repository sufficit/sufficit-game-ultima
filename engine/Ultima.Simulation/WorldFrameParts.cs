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

    // The slowest frame of each part, in two halves of the window: a read covers the last 15 to 30 seconds, so the
    // loading of the game leaves the measurement by itself.
    private static readonly long HalfWindow = 15 * Stopwatch.Frequency;
    private double[] _peak = new double[names.Length];
    private double[] _earlierPeak = new double[names.Length];
    private long _halfStart;

    // Garbage collections that ran inside each part: a pause belongs to the part it interrupts, not to its work.
    private readonly int[] _frameCollections = new int[names.Length];
    private int[] _peakCollections = new int[names.Length];
    private int[] _earlierPeakCollections = new int[names.Length];
    private int _collections;

    internal IReadOnlyList<string> Names => names;

    /// <summary>Smoothed milliseconds of a part.</summary>
    internal double this[int part] => _smoothed[part];

    /// <summary>Milliseconds of the slowest recent frame of a part, which the smoothed time hides.</summary>
    internal double Peak(int part) => Peak(part, Stopwatch.GetTimestamp());

    internal double Peak(int part, long now)
    {
        Roll(now);
        return Math.Max(_peak[part], _earlierPeak[part]);
    }

    /// <summary>Garbage collections, of any generation, that ran inside the slowest recent frame of a part.</summary>
    internal int PeakCollections(int part) => PeakCollections(part, Stopwatch.GetTimestamp());

    internal int PeakCollections(int part, long now)
    {
        Roll(now);
        return _peak[part] >= _earlierPeak[part] ? _peakCollections[part] : _earlierPeakCollections[part];
    }

    private static int Collections()
    {
        var total = 0;
        for (var generation = 0; generation <= GC.MaxGeneration; generation++) total += GC.CollectionCount(generation);
        return total;
    }

    private void Roll(long now)
    {
        if (now - _halfStart < HalfWindow) return;
        (_peak, _earlierPeak) = (_earlierPeak, _peak);
        (_peakCollections, _earlierPeakCollections) = (_earlierPeakCollections, _peakCollections);
        Array.Clear(_peak);
        Array.Clear(_peakCollections);
        if (now - _halfStart >= 2 * HalfWindow)
        {
            Array.Clear(_earlierPeak);
            Array.Clear(_earlierPeakCollections);
        }
        _halfStart = now;
    }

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
        Roll(now);
        Array.Clear(_frame);
        Array.Clear(_frameCollections);
        _collections = Collections();
        _stamp = now;
    }

    internal void Mark(int part) => Mark(part, Stopwatch.GetTimestamp());

    /// <summary>Gives the time since the previous mark to <paramref name="part"/>; a part may be marked more than once.</summary>
    internal void Mark(int part, long now)
    {
        _frame[part] += Stopwatch.GetElapsedTime(_stamp, now).TotalMilliseconds;
        _stamp = now;
        var collections = Collections();
        _frameCollections[part] += collections - _collections;
        _collections = collections;
    }

    /// <summary>Folds the frame in; a part that was not marked counts as zero.</summary>
    internal void End()
    {
        for (var part = 0; part < _frame.Length; part++)
        {
            _smoothed[part] += (_frame[part] - _smoothed[part]) * Weight;
            if (_frame[part] <= _peak[part]) continue;
            _peak[part] = _frame[part];
            _peakCollections[part] = _frameCollections[part];
        }
    }
}
