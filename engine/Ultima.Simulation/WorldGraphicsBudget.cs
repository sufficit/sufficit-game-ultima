namespace Ultima.Terrain;

// Economy profile: drops the render resolution under sustained pressure at 30 draws per second and recovers it slowly.
internal sealed class WorldGraphicsBudget
{
    internal static readonly double[] Scales = [1, .85, .70];
    internal const double ActiveFrameMs = 1000.0 / 30;
    internal const double IdleFrameMs = 1000.0 / 15;

    private int _level, _samples, _late, _stableWindows;
    private double _startedAt = double.NaN;

    internal double Scale => Scales[_level];

    // Drops stale timings while keeping the selected scale.
    internal void Reset()
    {
        _startedAt = double.NaN;
        _samples = _late = _stableWindows = 0;
    }

    // Returns whether the scale changed after a window of at least 12 draws and 1.6 s.
    internal bool Sample(double now, double interval, double submitMs)
    {
        if (double.IsNaN(_startedAt)) _startedAt = now;
        _samples++;
        // Late frames cover GPU backpressure as well as slow rendering on the browser thread.
        if (interval > ActiveFrameMs * 1.35 || submitMs > ActiveFrameMs * .8) _late++;
        if (_samples < 12 || now - _startedAt < 1600) return false;

        var previous = _level;
        var lateShare = (double)_late / _samples;
        if (lateShare >= .35)
        {
            _level = Math.Min(Scales.Length - 1, _level + 1);
            _stableWindows = 0;
        }
        else if (lateShare <= .08)
        {
            if (++_stableWindows >= 5)
            {
                _level = Math.Max(0, _level - 1);
                _stableWindows = 0;
            }
        }
        else
        {
            _stableWindows = 0;
        }

        _startedAt = now;
        _samples = _late = 0;
        return previous != _level;
    }
}
