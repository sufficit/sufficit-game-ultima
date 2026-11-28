using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class TerrainCache
{
    private sealed record MeshSignature(int PositionCount, double CenterHeight);
}
