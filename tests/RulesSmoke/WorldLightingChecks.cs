using Ultima.Terrain;

internal static class WorldLightingChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static double Epoch(int hour) =>
            new DateTimeOffset(2026, 6, 21, hour, 0, 0, TimeSpan.Zero).ToUnixTimeMilliseconds();
        var frame = new double[WorldLighting.FrameSize];

        var noon = new WorldLighting();
        noon.SetWeather(WorldWeather.Find("clear"), immediate: true);
        noon.Advance(0, Epoch(12), 16, 0, 0, frame);
        var sunny = (double[])frame.Clone();
        noon.Advance(16, Epoch(12), 16, 0, 0, frame);
        check("The first frame samples the sky and the light, then a steady sky reports no change",
            sunny[WorldLighting.Changed] == 1 && sunny[WorldLighting.SkyChanged] == 1 &&
            frame[WorldLighting.Changed] == 0 && frame[WorldLighting.SkyChanged] == 0);
        check("Clear noon has direct sun, shadows and full environment light",
            sunny[WorldLighting.Daylight] > .9 && sunny[WorldLighting.SunIntensity] > .5 &&
            sunny[WorldLighting.Shadows] == 1 && sunny[WorldLighting.NaturalLight] > .6 &&
            sunny[WorldLighting.Rain] == 0);

        var midnight = new WorldLighting();
        midnight.Advance(0, Epoch(0), 16, 0, 0, frame);
        check("Midnight turns the sun and its shadows off and darkens the fog",
            frame[WorldLighting.SunIntensity] < .01 && frame[WorldLighting.Shadows] == 0 &&
            frame[WorldLighting.SunDisc] == 0 && frame[WorldLighting.FogColor + 2] < sunny[WorldLighting.FogColor + 2]);

        noon.SetWeather(WorldWeather.Find("rain"), immediate: false);
        noon.Advance(32, Epoch(12), 325, 1, 0, frame);
        var halfway = frame[WorldLighting.Rain];
        for (var step = 0; step < 20; step++) noon.Advance(48 + step * 16, Epoch(12), 325, 1, 0, frame);
        check("Weather blends toward rain over drawn frames, then settles exactly",
            halfway is > .4 and < .6 && frame[WorldLighting.Rain] == 1 && frame[WorldLighting.Changed] == 0);
        check("Rain dims the sun, darkens and glints the ground and leans the drops with the wind",
            frame[WorldLighting.SunIntensity] < sunny[WorldLighting.SunIntensity] * .4 &&
            frame[WorldLighting.GroundGlint] > sunny[WorldLighting.GroundGlint] &&
            frame[WorldLighting.GroundEmissive] < sunny[WorldLighting.GroundEmissive] &&
            frame[WorldLighting.RainRate] == 1.8 && frame[WorldLighting.RainDirectionLow] > .5);

        noon.ResetSky();
        noon.Advance(400, Epoch(0), 16, 0, 0, frame);
        check("A world clock change samples the sky again on the next frame",
            frame[WorldLighting.SkyChanged] == 1 && frame[WorldLighting.Daylight] < .1);
    }
}
