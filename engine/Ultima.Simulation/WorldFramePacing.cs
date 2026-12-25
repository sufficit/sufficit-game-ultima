namespace Ultima.Terrain;

// Draw pacing and render resolution for a graphics profile. Economy and software rendering cap the draw rate and
// the resolution; the standard profile draws every frame within a pixel budget; the other profiles use the full DPR.
// The C# simulation and input sampling run every frame regardless; only GPU submissions are paced.
internal sealed class WorldFramePacing(bool economy, bool standard)
{
    internal const double SoftwareActiveDrawMs = 1000.0 / 24;
    internal const double SoftwareIdleDrawMs = 125;
    internal const double CappedWidth = 1280;
    internal const double CappedHeight = 720;

    private readonly WorldGraphicsBudget? _economy = economy ? new() : null;
    private readonly WorldFluidityBudget? _standard = standard ? new() : null;
    private double _manualScale;

    // Zero restores the profile's pacing. Manual scale is a fraction of the viewport's native DPR.
    internal void SetManualScale(int percent)
    {
        var scale = percent == 0 ? 0 : Math.Clamp(percent, 50, 100) / 100.0;
        if (_manualScale == scale) return;
        _manualScale = scale;
        Reset();
    }

    internal static WorldFramePacing ForProfile(string graphicsStyle) =>
        new(graphicsStyle == "economico", graphicsStyle == "padrao");

    internal bool UsesStandardBudget => _standard is not null;

    internal bool Capped(bool software) => software || _economy is not null;

    // Whether this frame submits a draw. Capped rendering waits for its interval, within 1 ms of jitter.
    internal bool DrawDue(double frameStart, double lastDrawAt, bool active, bool software)
    {
        if (!Capped(software)) return true;
        var interval = software
            ? active ? SoftwareActiveDrawMs : SoftwareIdleDrawMs
            : active ? WorldGraphicsBudget.ActiveFrameMs : WorldGraphicsBudget.IdleFrameMs;
        return frameStart - lastDrawAt >= interval - 1;
    }

    // Feeds a submitted draw to the profile budget; returns whether the render size must be applied again.
    internal bool AfterDraw(double frameStart, double drawDeltaMs, double submitMs, bool active, bool software)
    {
        if (software || _manualScale > 0) return false;
        if (_economy is not null)
        {
            if (active) return drawDeltaMs != 0 && _economy.Sample(frameStart, drawDeltaMs, submitMs);
            _economy.Reset();
            return false;
        }
        return _standard is not null && drawDeltaMs != 0 && _standard.Sample(frameStart, drawDeltaMs, submitMs);
    }

    // Timing windows restart after a resize or when the page becomes visible or hidden.
    internal void Reset()
    {
        _economy?.Reset();
        _standard?.Reset();
    }

    // Device pixel ratio of the render buffer for a CSS viewport; a missing size falls back to 1280 × 720.
    internal double Ratio(double width, double height, double dpr, bool software)
    {
        if (!(width > 0)) width = CappedWidth;
        if (!(height > 0)) height = CappedHeight;
        if (!(dpr > 0)) dpr = 1;
        if (Capped(software))
        {
            var limit = Math.Min(Math.Min(1, dpr), Math.Min(CappedWidth / width, CappedHeight / height));
            if (_manualScale > 0) return Math.Min(limit, dpr * _manualScale);
            return limit * (software ? 1 : _economy?.Scale ?? 1);
        }
        if (_manualScale > 0) return dpr * _manualScale;
        return _standard?.Ratio(width, height, dpr) ?? Math.Max(.25, dpr);
    }

    internal double ResolutionScale(bool software) =>
        software ? 1 : _manualScale > 0 ? _manualScale : _economy?.Scale ?? _standard?.Scale ?? 1;

    // Target of the standard profile, NaN otherwise.
    internal double TargetFps(bool software) => software || _standard is null ? double.NaN : _standard.TargetFps;
}
