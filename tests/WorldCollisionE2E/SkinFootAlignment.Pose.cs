using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SkinFootAlignment
{
    private sealed record Pose(double X, double Z, double Yaw, Foot[] Feet, double Scale, double[] Hands, double[][] Joints,
        double HeadY, Arm[] Arms);
}
