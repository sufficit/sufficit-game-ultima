namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Placed koi: the engine tells where each one swims (WorldKoiSwim.Place) and the scene moves its node.
    private void SwimFish()
    {
        foreach (var (uid, node) in _placements)
            if (_garden.Placed.All.TryGetValue(uid, out var placed) && WorldKoiSwim.Place(placed, _now) is { } swim)
                (node.Translation, node.Rotation) = swim;
    }
}
