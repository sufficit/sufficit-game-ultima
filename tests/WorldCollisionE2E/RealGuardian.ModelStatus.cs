using Microsoft.Playwright;
using static BrowserTest;

internal static partial class RealGuardian
{
    private sealed record ModelStatus(string State, string? Detail);
}
