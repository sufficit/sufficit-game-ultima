using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Garden
{
    private sealed record Map(long Revision, Placement[] Placements);
}
