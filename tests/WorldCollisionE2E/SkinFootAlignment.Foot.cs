using System.Text.Json.Nodes;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SkinFootAlignment
{
    private sealed record Foot(double Error, double HeightDelta, double Femur, double Tibia, double AnkleY, double Pitch);
}
