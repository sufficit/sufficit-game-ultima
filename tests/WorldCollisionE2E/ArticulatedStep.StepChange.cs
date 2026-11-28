using Microsoft.Playwright;
using static BrowserTest;

internal static partial class ArticulatedStep
{
    private sealed record StepChange(double Forward, double Shortened);
}
