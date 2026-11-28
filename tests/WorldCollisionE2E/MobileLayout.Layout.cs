using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class MobileLayout
{
    private sealed record Layout(int[] Viewport, Dictionary<string, Rect> Rects, Dictionary<string, Rect> Touch,
        Rect? Canvas, PageSize Page, string[] SmallTouchTargets, string[] Overlaps);
}
