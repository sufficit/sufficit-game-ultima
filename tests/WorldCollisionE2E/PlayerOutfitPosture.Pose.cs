using Microsoft.Playwright;
using static BrowserTest;

internal static partial class PlayerOutfitPosture
{
    private sealed record Pose(double X, double Y, double Z, double Pitch, double HeadY, double PelvisY, double PelvisOffset);
}
