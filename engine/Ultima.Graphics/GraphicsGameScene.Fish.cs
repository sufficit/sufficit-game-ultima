namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Placed koi: the engine says where each one swims and the scene moves its node.
    private void SwimFish() => Placements.Swim(_now);
}
