using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Garden
{
    private sealed record Parameters(double PoleHeight, double LightIntensity, double ScaleY, double RotationY);
}
