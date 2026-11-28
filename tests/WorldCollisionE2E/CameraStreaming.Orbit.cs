using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class CameraStreaming
{
    private sealed record Orbit(double Radius, double Alpha);
}
