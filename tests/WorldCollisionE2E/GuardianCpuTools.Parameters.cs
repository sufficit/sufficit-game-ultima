using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GuardianCpuTools
{
    private sealed record Parameters(double? PoleHeight, double? LightIntensity, double? LightLumens, int? LightRgb);
}
