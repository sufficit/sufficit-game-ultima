using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record EdgePoint(double Location, double[] Values);
}
