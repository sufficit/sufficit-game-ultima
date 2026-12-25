namespace Ultima.Terrain;

// Ground under a camera ray in a world with tunnels: tunnel chunks report the floor reachable from FootY.
internal sealed class WorldTunnelGround(WorldGround ground) : ITerrainGround
{
    internal double FootY = double.NaN;
    internal double Reach;

    public double Height(double x, double z) => ground.VisibleHeight(x, z, false, FootY, Reach);
}
