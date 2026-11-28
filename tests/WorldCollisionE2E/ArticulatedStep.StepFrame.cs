using Microsoft.Playwright;
using static BrowserTest;

internal static partial class ArticulatedStep
{
    private sealed record StepFrame(Point Start, StepChange? Result, Point End);
}
