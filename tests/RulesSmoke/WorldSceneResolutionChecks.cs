using Ultima.Terrain;

// The Sufficit.Graphics scene draws within the Standard pixel budget when its resolution is automatic
// (decisions/scene-pixel-budget.md).
internal static class WorldSceneResolutionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var budget = WorldFluidityBudget.PixelBudget;
        var desktop = WorldSceneResolution.Ratio(1920, 1080, 2, 0);
        var phone = WorldSceneResolution.Ratio(390, 844, 3, 0);
        check("Automatic resolution keeps the native ratio inside the Standard pixel budget",
            Math.Abs(1920 * 1080 * desktop * desktop - budget) < 1 && desktop > 0 && desktop < 2 &&
            Math.Abs(390 * 844 * phone * phone - budget) < 1 && phone > 1 && phone < 3);
        check("Automatic resolution is the Babylon.js Standard size before any adaptive step",
            desktop == WorldFramePacing.ForProfile("padrao").Ratio(1920, 1080, 2, false));
        check("Automatic resolution keeps the native ratio inside the budget and falls back to 1280 × 720",
            WorldSceneResolution.Ratio(960, 640, 1, 0) == 1 && WorldSceneResolution.Ratio(800, 600, 1.2, 0) == 1.2 &&
            WorldSceneResolution.Ratio(0, 0, 0, 0) == 1);
        check("A manual resolution is a share of the native ratio on every screen",
            WorldSceneResolution.Ratio(1920, 1080, 2, .5) == 1 && WorldSceneResolution.Ratio(960, 640, 1, .45) == .45 &&
            WorldSceneResolution.Ratio(390, 844, 3, 1) == 3);
    }
}
