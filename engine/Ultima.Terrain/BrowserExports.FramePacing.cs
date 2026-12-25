using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

// Draw pacing and render resolution of the game core, see WorldFramePacing.
internal static partial class BrowserExports
{
    [JSExport]
    internal static bool ConfigureFramePacing(string graphicsStyle)
    {
        _world.FramePacing = WorldFramePacing.ForProfile(graphicsStyle);
        return _world.FramePacing.UsesStandardBudget;
    }

    [JSExport]
    internal static bool FrameDrawDue(double frameStart, double lastDrawAt, bool active, bool software) =>
        _world.FramePacing.DrawDue(frameStart, lastDrawAt, active, software);

    [JSExport]
    internal static bool FrameAfterDraw(double frameStart, double drawDeltaMs, double submitMs, bool active, bool software) =>
        _world.FramePacing.AfterDraw(frameStart, drawDeltaMs, submitMs, active, software);

    [JSExport]
    internal static void ResetFramePacing() => _world.FramePacing.Reset();

    [JSExport]
    internal static void SetManualRenderScale(int percent) => _world.FramePacing.SetManualScale(percent);

    [JSExport]
    internal static double FrameRenderRatio(double width, double height, double dpr, bool software) =>
        _world.FramePacing.Ratio(width, height, dpr, software);

    // [resolution scale, target FPS or NaN] for diagnostics.
    [JSExport]
    internal static double[] FramePacingStatus(bool software) =>
        [_world.FramePacing.ResolutionScale(software), _world.FramePacing.TargetFps(software)];
}
