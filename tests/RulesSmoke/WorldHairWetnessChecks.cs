using System.Numerics;
using Ultima.Terrain;

// Wet hair is decided with no scene, page or graphics card.
internal static class WorldHairWetnessChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var hair = new WorldHairWetness();
        hair.Advance(1, 1.75);
        check("Rain soaks the hair", Near(hair.Level, .6321206f));
        hair.Advance(1, -1);
        check("Time never runs backwards for the hair", Near(hair.Level, .6321206f));
        hair.Advance(1, 1e6);
        check("Hair stops at the rain it receives", hair.Level == 1);
        hair.Advance(0, 1.75);
        check("Hair dries slower than it soaks", Near(hair.Level, .7470175f));
        check("Hair shows its wetness in eighths",
            WorldHairWetness.Shown(.6321206f) == .625f && WorldHairWetness.Shown(.05f) == 0 && WorldHairWetness.Shown(1) == 1);
        check("Dry hair keeps its colour and roughness",
            WorldHairWetness.Colour(new(.5f, .4f, .3f, .9f), 0) == new Vector4(.5f, .4f, .3f, .9f) && WorldHairWetness.Roughness(.5f, 0) == .5f);
        check("Wet hair darkens and keeps its opacity",
            Vector4.Distance(WorldHairWetness.Colour(new(.5f, .5f, .5f, .9f), 1), new(.39f, .39f, .39f, .9f)) < 1e-5f);
        check("Wet hair is smoother, within the limit",
            Near(WorldHairWetness.Roughness(.5f, 1), .27f) && WorldHairWetness.Roughness(.2f, 1) == .12f);
        check("Oil smooths the hair and dryness roughens it",
            Near(WorldHairWetness.Groomed(.5f, 1, 0), .2f) && Near(WorldHairWetness.Groomed(.5f, 0, 1), .8f)
            && WorldHairWetness.Groomed(.9f, 0, 1) == .96f);
    }

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 1e-5f;
}
