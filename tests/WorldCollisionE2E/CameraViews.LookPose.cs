using Microsoft.Playwright;
using static BrowserTest;

internal static partial class CameraViews
{
    private sealed record LookPose(double X, double Z, double Yaw, double Vertical, double Heading);
}
