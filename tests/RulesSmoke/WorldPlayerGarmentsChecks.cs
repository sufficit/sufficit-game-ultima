using System.Numerics;
using Ultima.Terrain;

// What the player wears is decided with no scene, page or graphics card.
internal static class WorldPlayerGarmentsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("The player wears the variant the page asks for",
            WorldPlayerGarments.Variant("\"hoodie\"") == "hoodie" && WorldPlayerGarments.Variant(" \"long-sleeve\" ") == "long-sleeve");
        check("An unknown variant is the shirt",
            WorldPlayerGarments.Variant("\"cape\"") == "shirt" && WorldPlayerGarments.Variant("") == "shirt" && WorldPlayerGarments.Variant("null") == "shirt");
        check("Only the hoodie has a hood",
            WorldPlayerGarments.HasHood("hoodie") && !WorldPlayerGarments.HasHood("shirt") && !WorldPlayerGarments.HasHood("long-sleeve"));
        check("The scarf's loose end shortens near the floor and never swings into the chest",
            WorldPlayerGarments.ScarfLength(3.4, 2, .98) == .98 &&
            Math.Abs(WorldPlayerGarments.ScarfLength(2.1, 2, .98) - .5) < 1e-9 &&
            WorldPlayerGarments.ScarfLength(1.9, 2, .98) == .05 &&
            WorldPlayerGarments.ScarfPitch(-.15) == .06 && WorldPlayerGarments.ScarfPitch(.4) == .4);
        check("The scarf is a lighter, rough cloth in the colour of the shirt",
            Vector3.Distance(WorldPlayerGarments.ScarfColour(0), new(.22f)) < 1e-6f &&
            Vector3.Distance(WorldPlayerGarments.ScarfColour(0xFF0000), new(1, .22f, .22f)) < 1e-6f &&
            WorldPlayerGarments.ScarfRoughness == .85f);
        check("The hoodie replaces the scarf of an outfit",
            WorldPlayerGarments.HasScarf("shirt", [0, 0, 0, 1]) && !WorldPlayerGarments.HasScarf("hoodie", [0, 0, 0, 1]) && !WorldPlayerGarments.HasScarf("shirt", [0, 0, 0, 0]));
        var own = true;
        for (var i = 0; i < WorldPlayerGarments.Complexions.Length; i++)
        {
            var tone = WorldPlayerGarments.Complexions[i];
            own &= WorldPlayerGarments.Complexion(((tone >> 16) & 255) / 255.0, ((tone >> 8) & 255) / 255.0, (tone & 255) / 255.0) == i;
        }
        check("Each complexion is the nearest to its own tone", own);
        check("The lightest and darkest skins take the ends of the scale",
            WorldPlayerGarments.Complexion(1, 1, 1) == 0 && WorldPlayerGarments.Complexion(0, 0, 0) == 2);
    }
}
