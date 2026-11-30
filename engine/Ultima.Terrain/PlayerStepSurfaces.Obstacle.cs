namespace Ultima.Terrain;

internal sealed partial class PlayerStepSurfaces
{
    // World-space bounds in metres and the obstacle's triangles, nine coordinates each.
    private sealed record Obstacle(double MinX, double MaxX, double MinZ, double MaxZ, double MinY, double MaxY, float[] Triangles);
}
