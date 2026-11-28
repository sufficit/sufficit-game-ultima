using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DialogLogLive
{
    private sealed record BadResponse(int Status, string Method, string Path, long At, string? Error);
}
