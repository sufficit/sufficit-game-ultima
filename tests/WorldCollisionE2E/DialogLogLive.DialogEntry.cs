using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class DialogLogLive
{
    private sealed record DialogEntry(string Id, string Npc, string Player, string Reply, string Source, int Ms);
}
