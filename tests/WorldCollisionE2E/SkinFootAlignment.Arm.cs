using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SkinFootAlignment
{
    private sealed record Arm(double Bend, double[] Wrist, double[] Finger, double Spread, double Lateral);
}
