using Ultima.Terrain;

// How the lighting frame maps onto the renderer is decided with no scene, page or graphics card.
internal static class WorldLightScaleChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var light = new double[WorldLighting.FrameSize];
        (light[WorldLighting.SunIntensity], light[WorldLighting.Hemisphere], light[WorldLighting.Environment]) = (2, .5, .8);
        var fitted = WorldLightScale.Fitted;
        check("The outdoor light keeps the scales fitted for the renderer",
            Near(fitted.SunOf(light), 3.3f) && Near(fitted.HemisphereOf(light, 100), .275f) && Near(fitted.EnvironmentOf(light, 100), .2f));
        check("The ambient setting scales the light around the garden",
            Near(fitted.HemisphereOf(light, 50), .1375f) && Near(fitted.EnvironmentOf(light, 50), .1f) &&
            fitted.HemisphereOf(light, 0) == 0 && fitted.EnvironmentOf(light, 0) == 0);
        check("The bloom setting scales the standard glow",
            Near(WorldLightScale.BloomOf(100), .05f) && Near(WorldLightScale.BloomOf(200), .1f) && WorldLightScale.BloomOf(0) == 0);
        var curved = new WorldLightScale(1, 1, 1, 2);
        check("A calibration can bend the light with an exponent",
            Near(curved.SunOf(light), 4) && Near(curved.HemisphereOf(light, 100), .25f) && Near(curved.EnvironmentOf(light, 100), .64f));
    }

    private static bool Near(float a, float b) => MathF.Abs(a - b) < 1e-5f;
}
