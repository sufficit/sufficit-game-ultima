namespace Ultima.Terrain;

internal sealed partial class WorldLighting
{
    private static readonly (double R, double G, double B) Overcast = (.41, .48, .57), Twilight = (.46, .30, .28),
        Night = (.036, .056, .10), Horizon = (.60, .69, .78);

    private void WriteLight(Span<double> frame)
    {
        double up = _sky[1], moonUp = _sky[4], illuminated = _sky[6], daylight = _sky[7], direct = _sky[8];
        var dusk = 4 * daylight * (1 - daylight);
        var moonGlow = Math.Max(0, moonUp) * illuminated * (1 - daylight);
        var sun = .95 * direct * Lerp(1, .27, _clouds);
        var hemisphere = (Lerp(.37, .56, daylight) + .15 * moonGlow) * Lerp(1, .90, _clouds);
        frame[SunIntensity] = sun;
        frame[SunDiffuse] = 1;
        frame[SunDiffuse + 1] = Lerp(.63, .95, direct);
        frame[SunDiffuse + 2] = Lerp(.38, .85, direct);
        frame[Hemisphere] = hemisphere;
        frame[NaturalLight] = Math.Min(1, (sun + hemisphere) / 1.51);
        frame[Shadows] = direct > .01 ? 1 : 0;
        frame[Environment] = Lerp(.38, 1, daylight);
        frame[SkyLevel] = Lerp(.12, 1, daylight) * Lerp(1, .62, _clouds);
        frame[SunDisc] = Math.Clamp((up + .012) * 40, 0, 1) * Lerp(1, .02, _clouds);
        frame[Moon] = Math.Clamp((moonUp + .012) * 40, 0, 1) * Lerp(1, .05, _clouds);
        frame[Fog] = _fog;

        // Clear fog runs from night to the horizon colour with a twilight tint; clouds move it
        // toward an overcast grey of the same brightness.
        var clear = Mix(Mix(Night, Horizon, daylight), Twilight, dusk * .52);
        var cloudy = Mix(Night, Overcast, daylight);
        var fog = Mix(clear, cloudy, _clouds);
        (frame[FogColor], frame[FogColor + 1], frame[FogColor + 2]) = fog;
        GroundLight(_rain, daylight, frame[GroundEmissive..]);
    }

    // The ambient base keeps both ground materials readable in shade; wet ground darkens and glints.
    private static void GroundLight(double rain, double daylight, Span<double> output)
    {
        var wet = Math.Min(1, rain);
        var light = Lerp(.55, 1, daylight);
        output[0] = Lerp(.63, .48, wet) * light;
        output[1] = Lerp(.65, .51, wet) * light;
        output[2] = Lerp(.60, .55, wet) * light;
        output[3] = Lerp(.025, .18, wet);
    }

    // Particles per second per unit of capacity, and the two velocity bounds blown by the local wind.
    private static void WriteRain(double rain, double windX, double windZ, Span<double> frame)
    {
        frame[RainRate] = 1.8 * rain;
        (frame[RainDirectionLow], frame[RainDirectionLow + 1], frame[RainDirectionLow + 2]) =
            (windX * .8 - .25, -21, windZ * .8 - .25);
        (frame[RainDirectionHigh], frame[RainDirectionHigh + 1], frame[RainDirectionHigh + 2]) =
            (windX * .8 + .25, -17, windZ * .8 + .25);
    }

    private static (double R, double G, double B) Mix((double R, double G, double B) a,
        (double R, double G, double B) b, double t) => (Lerp(a.R, b.R, t), Lerp(a.G, b.G, t), Lerp(a.B, b.B, t));
}
