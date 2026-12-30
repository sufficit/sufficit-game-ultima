using System.Numerics;
using Ultima.Terrain;

// The shape of the player's scarf, with no scene, page or graphics card.
internal static class WorldScarfShapeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 1e-6f;
        check("The scarf is a flattened roll around the neck",
            WorldScarfShape.Ring == .15f && WorldScarfShape.Thickness == .062f &&
            Near(WorldScarfShape.Flattening, new(1, .72f, 1.12f)) && Near(WorldScarfShape.Collar, new(0, 1.418f, .012f)));
        check("The loose end of the scarf hangs by its top from the anchor",
            Near(WorldScarfShape.Anchor, new(-.03f, 1.40f, -.088f)) && Near(WorldScarfShape.End, new(.07f, .20f, .022f)) &&
            Near(WorldScarfShape.EndCentre, new(0, -.10f, 0)));
        check("The loose end of the scarf keeps its full length at the height its length rule expects",
            Math.Abs(WorldPlayerGarments.ScarfLength(WorldScarfShape.End.Y, 0, 2) - 1) < 1e-6);
    }
}
