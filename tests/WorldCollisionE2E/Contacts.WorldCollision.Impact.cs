using static BrowserTest;

internal sealed partial class WorldCollision
{
    // G is the simulation step of the frame, in seconds.
    private sealed record Impact(double Z, double Bend, double Gap, double G = 0);
}
