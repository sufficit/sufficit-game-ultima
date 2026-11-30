namespace Ultima.Terrain;

internal static class TerrainDirtTracks
{
    private const double DryFadePerSecond = .042;
    private const double MudFadePerSecond = .0055;

    // Moisture is normalized. Dirt soaks in seconds and dries over minutes.
    internal static (double Moisture, double FadePerSecond) AdvanceWeather(double moisture, double rain, double seconds)
    {
        var target = Math.Clamp(rain, 0, 1);
        var response = target > moisture ? .55 : .006;
        var next = target + (moisture - target) * Math.Exp(-response * seconds);
        if (next < .0001) next = 0;
        var mud = next * next * (3 - 2 * next);
        return (next, DryFadePerSecond + (MudFadePerSecond - DryFadePerSecond) * mud);
    }
}
