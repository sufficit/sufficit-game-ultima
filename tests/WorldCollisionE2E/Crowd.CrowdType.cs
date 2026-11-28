using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Crowd
{
    private sealed record CrowdType(bool Ready, double Time, int[] Visible, int[] Vertices);
}
