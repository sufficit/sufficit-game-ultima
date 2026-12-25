namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private double PlayerStandingHeight => _sim.StandingHeight(BrowserExports.Height);

    private void ResetPlayerJump() => BrowserExports.ResetPlayerJump(_sim);
}
