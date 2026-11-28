using System.Globalization;
using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal sealed partial class Backpack
{
    private sealed record CollectRecord(string Item, string Kind, double? X, double? Z);
}
