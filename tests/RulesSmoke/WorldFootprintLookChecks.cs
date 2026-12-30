using Ultima.Terrain;

// How boot prints look is decided with no scene, page or graphics card.
internal static class WorldFootprintLookChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("The ground holds 48 boot prints that fade in 8 steps",
            WorldFootprintLook.Capacity == 48 && WorldFootprintLook.Levels == 8);
        check("A boot print fades evenly from solid to an eighth",
            WorldFootprintLook.Opacity(7) == 1 && WorldFootprintLook.Opacity(3) == .5f && WorldFootprintLook.Opacity(0) == .125f);
        check("The four boot prints share their picture side by side",
            WorldFootprintLook.Span(0) == (0f, .25f) && WorldFootprintLook.Span(1) == (.25f, .5f) &&
            WorldFootprintLook.Span(2) == (.5f, .75f) && WorldFootprintLook.Span(3) == (.75f, 1f));
    }
}
