using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record Boundary(PixelStrip Center, PixelStrip Neighbor, EdgePoint[] CenterEdge, EdgePoint[] NeighborEdge);
}
