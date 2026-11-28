using static BrowserTest;

internal sealed partial class WorldCollision
{
    private sealed record RestMetrics(int Frames, double RootDrift, double VerticalDrift, double Sway,
        double MaxPitch, double MaxAnkleOffset, double MaxKneeBend);
}
