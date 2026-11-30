namespace Ultima.Terrain;

/// <summary>
/// Weather blend and the scene lighting derived from the sky and the weather. The renderer calls
/// <see cref="Advance"/> once per drawn frame and applies the returned frame; see the index
/// constants for its layout. Colours are linear RGB in [0, 1].
/// </summary>
internal sealed partial class WorldLighting
{
    internal const int Changed = 0, SkyChanged = 1, SunIntensity = 2, SunDiffuse = 3, Hemisphere = 6,
        NaturalLight = 7, Shadows = 8, Environment = 9, SkyLevel = 10, SunDisc = 11, Moon = 12, Fog = 13,
        FogColor = 14, GroundEmissive = 17, GroundGlint = 20, Rain = 21, Wind = 22, Daylight = 23,
        RainRate = 24, RainDirectionLow = 25, RainDirectionHigh = 28, Sky = 31, SkySize = 10;
    internal const int FrameSize = Sky + SkySize;

    // The sky moves slowly; a new sample every ten seconds keeps the light current.
    internal const double SkyIntervalMs = 10_000;
    // Weather changes blend over about 650 ms of drawn frames.
    internal const double BlendMs = 650;

    private readonly double[] _sky = new double[SkySize];
    private WorldWeather.Profile _target = WorldWeather.Profiles[0];
    private double _clouds, _rain, _fog, _wind = WorldWeather.Profiles[0].Wind;
    private double _nextSky;
    private bool _hasSky;

    private double CurrentDaylight => _hasSky ? _sky[7] : 1;

    /// <summary>Sets the weather to approach; <paramref name="immediate"/> skips the blend.</summary>
    internal void SetWeather(WorldWeather.Profile target, bool immediate)
    {
        _target = target;
        if (immediate) (_clouds, _rain, _fog, _wind) = (target.Clouds, target.Rain, target.Fog, target.Wind);
    }

    /// <summary>Forces a new sky sample on the next frame, after the world clock changes.</summary>
    internal void ResetSky() => _hasSky = false;

    internal void Advance(double nowMs, double epochMs, double drawDeltaMs, double windX, double windZ,
        Span<double> frame)
    {
        var skyChanged = !_hasSky || nowMs >= _nextSky;
        if (skyChanged)
        {
            _nextSky = nowMs + SkyIntervalMs;
            WriteSky(WorldSky.At(epochMs), _sky);
            _hasSky = true;
        }
        var blending = _clouds != _target.Clouds || _rain != _target.Rain || _fog != _target.Fog ||
            _wind != _target.Wind;
        if (blending)
        {
            var blend = Math.Min(1, Math.Max(0, drawDeltaMs) / BlendMs);
            _clouds = Approach(_clouds, _target.Clouds, blend);
            _rain = Approach(_rain, _target.Rain, blend);
            _fog = Approach(_fog, _target.Fog, blend);
            _wind = Approach(_wind, _target.Wind, blend);
        }
        var changed = skyChanged || blending;
        frame[Changed] = changed ? 1 : 0;
        frame[SkyChanged] = skyChanged ? 1 : 0;
        if (changed) WriteLight(frame);
        _sky.CopyTo(frame[Sky..]);
        frame[Rain] = _rain;
        frame[Wind] = _wind;
        frame[Daylight] = CurrentDaylight;
        WriteRain(_rain, windX, windZ, frame);
    }

    /// <summary>Writes the ground emissive colour and specular glint for the current light.</summary>
    internal void WriteGround(Span<double> output) => GroundLight(_rain, CurrentDaylight, output);

    internal static void WriteSky(WorldSky.Sample sky, Span<double> output)
    {
        output[0] = sky.Sun.East;
        output[1] = sky.Sun.Up;
        output[2] = sky.Sun.North;
        output[3] = sky.Moon.East;
        output[4] = sky.Moon.Up;
        output[5] = sky.Moon.North;
        output[6] = sky.Illumination;
        output[7] = sky.Daylight;
        output[8] = sky.DirectSun;
        output[9] = sky.Phase;
    }

    private static double Approach(double value, double target, double blend)
        => Math.Abs(value - target) < .002 ? target : Lerp(value, target, blend);

    private static double Lerp(double a, double b, double t) => a + (b - a) * t;
}
