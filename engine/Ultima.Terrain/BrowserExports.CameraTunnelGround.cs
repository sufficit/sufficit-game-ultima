namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    // Ground under a camera ray in a world with tunnels: tunnel chunks report the floor reachable from FootY.
    private sealed class CameraTunnelGround : ITerrainGround
    {
        internal double FootY = double.NaN;

        public double Height(double x, double z) => VisibleGroundHeight(x, z, false, FootY);
    }
}
