using static BrowserTest;

using System.Text.Json;

internal sealed partial class WorldCollision
{
    private sealed record LogSample(double Z, FootContact[] Feet);
}
