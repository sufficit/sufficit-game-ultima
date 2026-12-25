using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // One placed lantern: its clamped WorldLanterns settings, ground position and the nodes switched each frame.
    private sealed record Lantern(double[] Settings, double X, double Z, Node Lit, Node Unlit, Node Light);
}
