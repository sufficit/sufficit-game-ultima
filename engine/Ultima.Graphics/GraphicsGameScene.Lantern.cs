using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // One placed lantern: the engine's lantern, which decides the light, and the nodes that show it.
    private sealed record Lantern(WorldLantern State, Node Lit, Node Unlit, Node Light);
}
