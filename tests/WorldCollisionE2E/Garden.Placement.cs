using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Garden
{
    private sealed record Placement(string Uid, string Asset, Parameters? Parameters);
}
