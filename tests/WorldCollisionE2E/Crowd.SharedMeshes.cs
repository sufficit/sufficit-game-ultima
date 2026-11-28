using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Crowd
{
    private sealed record SharedMeshes(bool Skeleton, bool Palette, bool Compiled, string? Renderer);
}
