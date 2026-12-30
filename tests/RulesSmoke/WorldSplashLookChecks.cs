using System.Numerics;
using Ultima.Terrain;

// The look of a rain splash is decided with no scene, page or graphics card.
internal static class WorldSplashLookChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var (right, left) = (WorldSplashLook.Right, WorldSplashLook.Left);
        check("A rain splash opens evenly to both sides", left == right with { X = -right.X } && right.X > 0);
        check("A rain splash rises from the leaf", right == new Vector3(1, .8f, -.45f));
        check("A rain splash is pale blue and see-through", WorldSplashLook.Colour == new Vector4(.68f, .86f, 1, .68f));
        check("Rain breaks on the leaves of every kind of plant",
            WorldSplashLook.Breaks("foliage") && WorldSplashLook.Breaks("Leaves") && WorldSplashLook.Breaks("bilberry_lod1"));
        check("Rain does not break on bark, flowers or a part with no material",
            !WorldSplashLook.Breaks("bark") && !WorldSplashLook.Breaks("Flowers") && !WorldSplashLook.Breaks(null));
    }
}
