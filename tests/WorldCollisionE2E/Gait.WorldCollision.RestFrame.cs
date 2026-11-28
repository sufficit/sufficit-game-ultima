using static BrowserTest;

internal sealed partial class WorldCollision
{
    private sealed record RestFrame(double X, double Y, double Z, double G, double Bend, double Roll, RestFoot[] Feet);
}
