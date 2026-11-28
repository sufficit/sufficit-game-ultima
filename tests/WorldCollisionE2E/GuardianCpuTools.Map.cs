using System.Text.Json;
using Microsoft.Playwright;
using static BrowserTest;

internal static partial class GuardianCpuTools
{
    private sealed record Map(int Revision, Placement[] Placements);
}
