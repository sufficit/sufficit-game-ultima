using static BrowserTest;

using System.Text.Json;

internal sealed partial class WorldCollision
{
    private sealed record FootContact(double Sole, double Floor, double? Log);
}
