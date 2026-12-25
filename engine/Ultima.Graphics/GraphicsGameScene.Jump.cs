namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private double GroundHeight(double x, double z) => _world.Ground.Surface.Height(x, z);

    private double PlayerStandingHeight => _sim.StandingHeight(_groundHeight);

    private void ResetPlayerJump() => _playerSession.ResetJump(_sim);
}
