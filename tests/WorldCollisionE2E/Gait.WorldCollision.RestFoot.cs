using static BrowserTest;

internal sealed partial class WorldCollision
{
    private sealed record RestFoot(Position Ankle, Position Hip, double Up, double Knee);
}
