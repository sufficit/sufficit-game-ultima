using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class Backpack
{
    private sealed record Target(string? Name = null, double X = 0, double Z = 0);
}
