using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class MobileLayout
{
    private sealed record PageSize(int ScrollW, int ClientW, int ScrollH, int ClientH);
}
