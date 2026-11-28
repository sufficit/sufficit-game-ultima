using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Crowd
{
    private sealed record CrowdState(int Requested, int DistanceCulled, int FrustumCulled, double Fps, double Cutoff,
        CrowdType[] Types, string? Error);
}
