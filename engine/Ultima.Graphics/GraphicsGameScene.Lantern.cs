using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The nodes that show one placed lantern; the engine decides its light (WorldLanternLayer).
    private sealed record Lantern(Node Lit, Node Unlit, Node Light);
}
