using Microsoft.Playwright;
using static BrowserTest;

internal static partial class LocalPreferences
{
    private sealed record Pose(double X, double Z, double Ry);
}
