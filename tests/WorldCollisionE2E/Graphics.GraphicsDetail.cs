using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class Graphics
{
    private sealed record GraphicsDetail(int? Cascades, double Fps, string Gpu, double WebGlVersion, bool Shadow, bool SupportsCsm, bool SupportsSsao);
}
