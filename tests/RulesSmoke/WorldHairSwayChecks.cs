using System.Numerics;
using Ultima.Terrain;

// Hair moves with no scene, page or graphics card.
internal static class WorldHairSwayChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var still = After(10, Vector3.Zero, 0);
        check("hair hangs still without wind", still.Bend == Vector3.Zero && still.Clump == 0);
        var windy = After(10, Vector3.UnitX, 0);
        check("hair leans with the wind", Near(windy.Bend.X, .027f) && windy.Bend.Z == 0);
        check("hair takes time to lean", After(.05, Vector3.UnitX, 0).Bend.X is > 0 and < .02f);
        check("a gale bends hair no further than a strong wind", After(10, new Vector3(9, 0, 0), 0).Bend == windy.Bend);
        var soaked = After(10, Vector3.UnitX, 1);
        check("wet hair sags, draws together and leans less",
            Near(soaked.Bend.Y, -.013f) && Near(soaked.Clump, .018f) && Near(soaked.Bend.X, .0135f));
        check("wet hair answers the wind more slowly",
            After(.05, Vector3.UnitX, 1).Bend.X / soaked.Bend.X < After(.05, Vector3.UnitX, 0).Bend.X / windy.Bend.X);
        check("wind makes hair flutter more and water less",
            Reach(windy) > Reach(still) && Reach(soaked) < Reach(windy) && Reach(still) > 0);
        check("opposite groups flutter in opposite directions",
            (windy.Flutter(16, 64) + windy.Flutter(48, 64)).Length() < 1e-6f);
    }

    private static WorldHairSway After(double seconds, Vector3 wind, float wet)
    {
        var sway = new WorldHairSway();
        sway.Advance(0, seconds, wind, wet);
        return sway;
    }

    private static float Reach(WorldHairSway sway) => sway.Flutter(16, 64).Length();

    private static bool Near(float value, float expected) => Math.Abs(value - expected) < 1e-5f;
}
