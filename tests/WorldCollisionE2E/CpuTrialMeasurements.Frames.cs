using Microsoft.Playwright;

internal sealed partial class CpuTrialMeasurements
{
    private sealed record Frames(int Count, int Slow, double MaxMs);
}
