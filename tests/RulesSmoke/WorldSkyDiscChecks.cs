using System.Numerics;
using Ultima.Terrain;

// The look of the sun and the moon is decided with no scene, page or graphics card.
internal static class WorldSkyDiscChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("The sun keeps its size and warm glow", WorldSkyDisc.Sun == new WorldSkyDisc(.88f, new Vector3(1, .82f, .52f), 3));
        check("The moon keeps its size and cool glow", WorldSkyDisc.Moon == new WorldSkyDisc(.96f, new Vector3(.88f, .91f, .96f), 3));
        check("The sun and the moon stand 75 m from the eye", WorldSkyDisc.Distance == 75);
        check("A disc at the faintest level stays hidden", !WorldSkyDisc.Shows(0) && !WorldSkyDisc.Shows(.05));
        check("A disc above the faintest level shows", WorldSkyDisc.Shows(.051) && WorldSkyDisc.Shows(1));
    }
}
