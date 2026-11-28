using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainSeams
{
    private sealed record PixelStrip(int Width, int Height, double UScale, double VScale, double UOffset, double VOffset,
        int X, int Y, int Stride, byte[] Pixels);
}
