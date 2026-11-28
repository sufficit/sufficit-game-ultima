using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class CommandConflicts
{
    internal sealed record Observation(string Url, bool Expected);
}
