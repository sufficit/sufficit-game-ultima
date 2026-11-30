using Ultima.Terrain;

internal static class DirtTrackWeatherChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var dry = TerrainDirtTracks.AdvanceWeather(0, 0, 1);
        var mud = TerrainDirtTracks.AdvanceWeather(0, 1.5, 20);
        var afterRain = TerrainDirtTracks.AdvanceWeather(mud.Moisture, 0, 30);
        var dryAgain = TerrainDirtTracks.AdvanceWeather(afterRain.Moisture, 0, 1200);

        check("Dry dirt boot prints keep their baseline fade", dry == (0d, .042));
        check("Mud preserves boot prints at least seven times longer than dry dirt",
            mud.Moisture < 1 && mud.FadePerSecond < dry.FadePerSecond / 7);
        check("Mud still fades at less than a quarter of the dry rate 30 seconds after rain",
            afterRain.Moisture < mud.Moisture && afterRain.FadePerSecond < dry.FadePerSecond / 4);
        check("Dried mud returns to the dry fade rate",
            Math.Abs(dryAgain.FadePerSecond - dry.FadePerSecond) < .000001);
    }
}
