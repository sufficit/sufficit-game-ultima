using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The stone lantern is a catalog model with a glowing flame; this adds the light that flame gives.
    private void LightStoneLantern(Node node, WorldLantern lantern) =>
        AddLanternLight(node, lantern, node.AddChild(new Node("lantern-lit")), node.AddChild(new Node("lantern-unlit")));
}
