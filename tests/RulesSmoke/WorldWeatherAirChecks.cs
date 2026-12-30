using Ultima.Terrain;

/// <summary>The rain, fog and wind a view draws for each weather.</summary>
internal static class WorldWeatherAirChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-5;

        var clear = WorldWeather.Find("clear");
        var heavy = WorldWeather.Find("heavy-rain");
        check("Rain is none in clear weather and full, not more, in heavy rain",
            WorldWeatherAir.Rain(clear.Rain) == 0 && WorldWeatherAir.Rain(heavy.Rain) == 1);
        check("Clear weather leaves 37% of the light at about 140 m",
            Near(WorldWeatherAir.FogDensity(clear.Fog), .0071875));
        check("The wind blows 1.5 m/s in clear weather and 6 m/s in heavy rain",
            Near(WorldWeatherAir.WindSpeed(clear.Wind), 1.5) && Near(WorldWeatherAir.WindSpeed(heavy.Wind), 6));
    }
}
