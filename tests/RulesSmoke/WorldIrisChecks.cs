using Ultima.Terrain;

// The eye colour is decided with no scene, page or graphics card.
internal static class WorldIrisChecks
{
    internal static void Run(Action<string, bool> Check)
    {
        byte[] irisPixels = [150, 80, 20, 99, 100, 70, 50, 255, 255, 150, 30, 1, 20, 2, 1, 255, 220, 220, 220, 255];
        WorldIris.Tint(irisPixels, new(.1, .5, 1));
        Check("Iris matches Babylon including partial saturation, clipping, alpha, pupil and white",
            irisPixels.AsSpan().SequenceEqual(new byte[] { 30, 151, 255, 99, 55, 103, 170, 255, 55, 255, 255, 1, 20, 2, 1, 255, 220, 220, 220, 255 }));

        byte[] brown = [150, 80, 20, 255], brighter = [225, 120, 30, 255];
        WorldIris.Tint(brown, new(.1, .3, .4));
        WorldIris.Tint(brighter, new(.1, .3, .4));
        Check("A brighter iris stays brighter in the new colour", brighter[1] > brown[1] && brighter[2] > brown[2]);

        WorldIris.Tint([], new(.1, .5, 1));
        var refused = false;
        try { WorldIris.Tint(new byte[5], new(.1, .5, 1)); }
        catch (ArgumentException) { refused = true; }
        Check("The iris refuses an incomplete pixel", refused);
    }
}
