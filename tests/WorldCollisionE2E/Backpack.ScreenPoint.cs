using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class Backpack
{
    private sealed record ScreenPoint(double X, double Y, double Alt);
}
