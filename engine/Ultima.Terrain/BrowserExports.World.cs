using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldLighting Lighting = new();
    private static readonly double[] LightingFrame = new double[WorldLighting.FrameSize];
    private static readonly double[] GroundLightResult = new double[4];

    [JSExport]
    internal static double[] SampleSky(double unixMilliseconds)
    {
        var sky = new double[WorldLighting.SkySize];
        WorldLighting.WriteSky(WorldSky.At(unixMilliseconds), sky);
        return sky;
    }

    [JSExport]
    internal static double[] WeatherProfile(string id)
    {
        var profile = WorldWeather.Find(id);
        return [profile.Clouds, profile.Rain, profile.Fog, profile.Wind];
    }

    /// <summary>Sets the weather the scene approaches; <paramref name="immediate"/> skips the blend.</summary>
    [JSExport]
    internal static void SetWeather(string id, bool immediate) => Lighting.SetWeather(WorldWeather.Find(id), immediate);

    /// <summary>Samples the sky again on the next frame, after the world clock changes.</summary>
    [JSExport]
    internal static void ResetSky() => Lighting.ResetSky();

    /// <summary>
    /// Advances the weather blend and returns the lighting frame; see <see cref="WorldLighting"/> for the
    /// layout. <paramref name="epochMs"/> is the world clock and <paramref name="nowMs"/> the monotonic clock.
    /// </summary>
    [JSExport]
    internal static double[] AdvanceLighting(double nowMs, double epochMs, double drawDeltaMs, double windX, double windZ)
    {
        Lighting.Advance(nowMs, epochMs, drawDeltaMs, windX, windZ, LightingFrame);
        return LightingFrame;
    }

    /// <summary>Ground emissive colour (RGB) and specular glint for a newly created ground material.</summary>
    [JSExport]
    internal static double[] GroundLight()
    {
        Lighting.WriteGround(GroundLightResult);
        return GroundLightResult;
    }
}
