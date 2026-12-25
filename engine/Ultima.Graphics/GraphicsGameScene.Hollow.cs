using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The bare soil an uprooted plant left behind.
    private sealed record Hollow(double X, double Y, double Z, double Radius, double SinceMs, Node Node);
}
