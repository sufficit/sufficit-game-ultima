using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class MobileLayout
{
    // ---------- auxiliares ----------

    private sealed record View(string Name, int Width, int Height, bool Mobile);
}
