using Ultima.Terrain;

internal static partial class PlayerCameraTraceChecks
{
    private sealed class FlatGround : ITerrainGround
    {
        public double Height(double x, double z) => 0;
    }
}
