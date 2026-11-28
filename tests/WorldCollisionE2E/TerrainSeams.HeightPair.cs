using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record HeightPair(double Visible, double Simulated);
}
