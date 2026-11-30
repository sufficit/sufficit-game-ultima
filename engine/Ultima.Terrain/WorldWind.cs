namespace Ultima.Terrain;

/// <summary>A continuous outdoor wind field, with east (+X) and north (+Z) in metres per second.</summary>
internal static class WorldWind
{
    // Convert the existing weather profile strength to a plausible game-world breeze.
    internal const double MetresPerSecondPerStrength = 32;

    internal static (double East, double North) At(double x, double z, double seconds, double strength)
    {
        var bearing = 1.4 + .70 * Math.Sin(x * .027 + z * .014 - seconds * .043)
            + .53 * Math.Sin(z * .035 - x * .017 + seconds * .028);
        var gust = 1 + .22 * Math.Sin(seconds * .76 - x * .070 - z * .062)
            + .16 * Math.Sin(z * .052 + x * .026 - seconds * .23);
        var speed = Math.Max(0, strength) * MetresPerSecondPerStrength * gust;
        return (Math.Sin(bearing) * speed, Math.Cos(bearing) * speed);
    }
}
