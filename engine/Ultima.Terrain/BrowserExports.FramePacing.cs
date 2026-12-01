using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

// Draw pacing and render resolution of the game core, see WorldFramePacing.
internal static partial class BrowserExports
{
    private static WorldFramePacing _framePacing = new(false, false);

    [JSExport]
    internal static bool ConfigureFramePacing(string graphicsStyle)
    {
        _framePacing = WorldFramePacing.ForProfile(graphicsStyle);
        return _framePacing.UsesStandardBudget;
    }

    [JSExport]
    internal static bool FrameDrawDue(double frameStart, double lastDrawAt, bool active, bool software) =>
        _framePacing.DrawDue(frameStart, lastDrawAt, active, software);

    [JSExport]
    internal static bool FrameAfterDraw(double frameStart, double drawDeltaMs, double submitMs, bool active, bool software) =>
        _framePacing.AfterDraw(frameStart, drawDeltaMs, submitMs, active, software);

    [JSExport]
    internal static void ResetFramePacing() => _framePacing.Reset();

    [JSExport]
    internal static void SetManualRenderScale(int percent) => _framePacing.SetManualScale(percent);

    [JSExport]
    internal static double FrameRenderRatio(double width, double height, double dpr, bool software) =>
        _framePacing.Ratio(width, height, dpr, software);

    // [resolution scale, target FPS or NaN] for diagnostics.
    [JSExport]
    internal static double[] FramePacingStatus(bool software) =>
        [_framePacing.ResolutionScale(software), _framePacing.TargetFps(software)];
}
