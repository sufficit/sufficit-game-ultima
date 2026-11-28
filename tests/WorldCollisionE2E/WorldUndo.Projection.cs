using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class WorldUndo
{
    private sealed record Projection(float X, float Y, double Height);
}
