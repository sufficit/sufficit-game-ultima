namespace Ultima.Terrain;

// Standard profile: caps the pixel area at 1280 × 720, targets 60 or 90 FPS and lowers the resolution when the
// average pace misses the target, restoring it only after long stable periods.
internal sealed class WorldFluidityBudget
{
    internal static readonly double[] Scales = [1, .85, .70];
    internal const double PixelBudget = 1280 * 720;

    private int _level, _fastStreak, _stableWindows, _samples, _late, _busy;
    private double _targetFps = 60, _startedAt = double.NaN, _elapsed;

    internal double Scale => Scales[_level];
    internal double TargetFps => _targetFps;

    internal void Reset()
    {
        _targetFps = 60;
        _fastStreak = _stableWindows = 0;
        ClearWindow(double.NaN);
    }

    internal bool Sample(double now, double interval, double submitMs)
    {
        if (interval <= 0) return false;
        // A 60 Hz display must not be mistaken for a 90 Hz display after a few short frames.
        _fastStreak = interval <= 1000.0 / 85 ? _fastStreak + 1 : 0;
        if (_targetFps == 60 && _fastStreak >= 24)
        {
            _targetFps = 90;
            _stableWindows = 0;
            ClearWindow(double.NaN);
        }

        if (double.IsNaN(_startedAt)) _startedAt = now;
        var frameMs = 1000 / _targetFps;
        _samples++;
        _elapsed += interval;
        if (interval > frameMs * 1.15) _late++;
        if (submitMs > frameMs * .65) _busy++;
        if (_samples < 12 || now - _startedAt < 900) return false;

        var previous = _level;
        var pace = frameMs * _samples / _elapsed;
        var lateShare = (double)_late / _samples;
        // Preserve detail when short timing spikes leave the average close to the target.
        if (pace < .95 && lateShare >= .12)
        {
            _level = Math.Min(Scales.Length - 1, _level + 1);
            _stableWindows = 0;
        }
        else if (pace >= .98 && lateShare <= .10 && (double)_busy / _samples <= .05)
        {
            if (++_stableWindows >= 8)
            {
                _level = Math.Max(0, _level - 1);
                _stableWindows = 0;
            }
        }
        else
        {
            _stableWindows = 0;
        }
        ClearWindow(now);
        return previous != _level;
    }

    // Device pixel ratio for a viewport: at most the DPR, within the pixel budget, times the current scale.
    internal double Ratio(double width, double height, double dpr) =>
        Math.Min(dpr, Math.Sqrt(PixelBudget / (width * height))) * Scales[_level];

    private void ClearWindow(double now)
    {
        _startedAt = now;
        _samples = _late = _busy = 0;
        _elapsed = 0;
    }
}
