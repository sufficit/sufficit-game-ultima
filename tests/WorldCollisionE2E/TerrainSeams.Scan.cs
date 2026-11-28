using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record Scan(Boundary East, Boundary North, int Vertices, HeightPair[] Wall);
}
