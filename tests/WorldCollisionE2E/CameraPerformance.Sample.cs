using Microsoft.Playwright;
using static BrowserTest;

internal static partial class CameraPerformance
{
    private sealed record Sample(double[] Distances, double[] BatchMs, int Obstacles, int Candidates, double MeshMs, double TerrainMs);
}
