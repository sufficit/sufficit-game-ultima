using Microsoft.Playwright;
using static BrowserTest;

internal static partial class SharedEnvironmentPresence
{
    private sealed record Position(double X, double Z, double Ry, bool Rigged);
}
