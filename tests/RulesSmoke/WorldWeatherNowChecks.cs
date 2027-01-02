using Ultima.Terrain;

/// <summary>The weather the engine holds and what a view draws of it.</summary>
internal static class WorldWeatherNowChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var lighting = new WorldLighting();
        var weather = new WorldWeatherNow();
        check("The weather starts clear and dry", weather.Mode == "clear" && weather.Rain == 0);
        weather.Choose(" \"heavy-rain\" ", lighting);
        check("A quoted weather id is understood", weather.Mode == "heavy-rain" && weather.Wind == .24);
        check("Rain reaches a character in the open and not under a roof",
            weather.RainOn(sheltered: false) == 1 && weather.RainOn(sheltered: true) == 0);
        weather.Choose("unknown", lighting);
        check("An unknown weather id means clear weather", weather.Mode == "clear");

        var light = new double[WorldLighting.FrameSize];
        light[WorldLighting.Rain] = 1.5;
        light[WorldLighting.Fog] = .64;
        light[WorldLighting.Wind] = .24;
        var drawn = WorldWeatherNow.Drawn(light, fog: true, wind: true);
        check("A frame draws its rain, fog and wind",
            drawn.Rain == 1 && Math.Abs(drawn.Fog - .01) < 1e-5 && Math.Abs(drawn.Wind - 6) < 1e-5);
        var plain = WorldWeatherNow.Drawn(light, fog: false, wind: false);
        check("Fog and wind turned off leave only the rain", plain is { Rain: 1, Fog: 0, Wind: 0 });
    }
}
