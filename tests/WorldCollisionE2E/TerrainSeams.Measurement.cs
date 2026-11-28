using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record Measurement(double East, double North, int Vertices, double GeometryGap, double WallError);
}
