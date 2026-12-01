using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SharedEnvironmentPresence
{
    private sealed record Peer(string Id, string? Room);
}
