using System.Collections.Concurrent;
using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;
using static Microsoft.Playwright.Assertions;

internal sealed partial class WorldClock
{
    private sealed record Weather(string Mode, double Rain, int Drops);
}
