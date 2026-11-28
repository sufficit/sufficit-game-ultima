using Microsoft.Playwright;
using static BrowserTest;

internal static partial class CameraViews
{
    private sealed record Stance(double X, double Z, double Left, double Right);
}
