using static BrowserTest;

using System.Text.Json;

internal sealed partial class WorldCollision
{
    private sealed record StepFrame(double Z, double[] Heights, double[] Knees);
}
