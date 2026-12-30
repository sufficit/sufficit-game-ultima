using Ultima.Terrain;

// How loose strands reflect light is decided with no scene, page or graphics card.
internal static class WorldHairFibreChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var plain = Look(null, 0, 0);
        check("Strands that are not coily keep the usual highlight",
            Near(plain.Roughness, .52f) && plain.Coil is null && Look("wavy", 0, 0) == plain && Look("curly", 0, 0) == plain);
        check("Oil smooths loose strands and dryness roughens them",
            Near(Look(null, 1, 0).Roughness, .22f) && Near(Look(null, 0, 1).Roughness, .82f) &&
            Near(Look("coily", 1, 0).Roughness, .35f) && Near(Look("coily", 0, 1).Roughness, .87f));
        check("Coily strands stretch the highlight, which oil strengthens",
            Look("coily", 0, 0).Coil is { } dry && Look("coily", 1, 0).Coil is { } oiled &&
            Near(dry.Specular, .55f) && Near(oiled.Specular, .85f) &&
            dry.Anisotropy == .71f && dry.Transmission == .09f &&
            oiled.Anisotropy == dry.Anisotropy && oiled.Transmission == dry.Transmission);
    }

    private static WorldHairFibre Look(string? pattern, float oil, float dryness) =>
        WorldHairFibre.For(new WorldCastStyle { Fiber = new(0, pattern, oil, dryness) });

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 1e-5f;
}
