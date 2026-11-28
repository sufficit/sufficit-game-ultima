using static BrowserTest;

internal sealed partial class WorldCollision
{
    private sealed record RemotePose(Position? Actor, Position? Label, bool? ActorEnabled, bool? LabelEnabled, double Arm);
}
