using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Tunnel
{
    private sealed record TunnelPose(double X, double Y, double Z, double Radius);
}
