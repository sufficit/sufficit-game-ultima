using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Tunnel
{
    internal sealed record ChunkVolume(bool Volume, int TotalVertices);
}
