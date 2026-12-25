namespace Ultima.Terrain;

// Device pixel ratio the Sufficit.Graphics scene draws at for a CSS viewport
// (decisions/scene-pixel-budget.md). Automatic (scale 0) keeps the native ratio inside the Standard
// pixel budget of the Babylon.js scene (WorldFluidityBudget.PixelBudget, 1280 × 720) and lowers it
// above: the scene's cost follows its pixels, and at the native ratio of a large or high-density view
// the output pass alone exceeded the frame budget
// (docs/activities/202612040310-graphics-renderer-parity.md). A manual scale is a share of the
// native ratio on every screen. A missing size falls back to 1280 × 720.
internal static class WorldSceneResolution
{
    internal static double Ratio(double width, double height, double dpr, double scale)
    {
        if (!(width > 0)) width = WorldFramePacing.CappedWidth;
        if (!(height > 0)) height = WorldFramePacing.CappedHeight;
        if (!(dpr > 0)) dpr = 1;
        if (scale > 0) return dpr * scale;
        return Math.Min(dpr, Math.Sqrt(WorldFluidityBudget.PixelBudget / (width * height)));
    }
}
