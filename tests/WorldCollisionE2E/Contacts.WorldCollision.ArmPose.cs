using static BrowserTest;

internal sealed partial class WorldCollision
{
    private sealed record ArmPose(bool Overlap, Position Player, Position Remote, double LeftBend, double RightBend);
}
