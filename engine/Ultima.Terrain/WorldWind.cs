namespace Ultima.Terrain;

/// <summary>A continuous outdoor wind field, with east (+X) and north (+Z) in metres per second.</summary>
internal static class WorldWind
{
    // Convert the existing weather profile strength to a plausible game-world breeze.
    internal const double MetresPerSecondPerStrength = 32;

    internal static (double East, double North) At(double x, double z, double seconds, double strength)
    {
        var prevailing = (seconds % 2400) * (Math.Tau / 2400);
        var bearing = prevailing + .70 * Math.Sin(x * .027 + z * .014 - seconds * .043)
            + .53 * Math.Sin(z * .035 - x * .017 + seconds * .028);
        var gust = 1 + .22 * Math.Sin(seconds * .76 - x * .070 - z * .062)
            + .16 * Math.Sin(z * .052 + x * .026 - seconds * .23)
            // A shorter travelling gust lets nearby crowns respond at different times.
            + .22 * Math.Sin(x * .21 + z * .14 - seconds * 1.37);
        var speed = Math.Max(0, strength) * MetresPerSecondPerStrength * gust;
        return (Math.Sin(bearing) * speed, Math.Cos(bearing) * speed);
    }

    // Sampling stays in the terrain runtime. The renderer crosses the WASM
    // boundary once per canopy update for all rooted world positions.
    internal static double[] SampleCanopy(double[] positions, double seconds, double strength)
    {
        var result = new double[positions.Length];
        for (var i = 0; i + 1 < positions.Length; i += 2)
        {
            var wind = At(positions[i], positions[i + 1], seconds, strength);
            result[i] = wind.East;
            result[i + 1] = wind.North;
        }
        return result;
    }

    // World-anchored cells prevent the arrows from moving with the player.
    // Each cell is [world X, world Z, east m/s, north m/s].
    internal static double[] SampleRadar(double x, double z, double seconds, double strength)
    {
        const int spacing = 9, cells = 9;
        const int half = cells / 2;
        var centerX = Math.Round(x / spacing) * spacing;
        var centerZ = Math.Round(z / spacing) * spacing;
        var result = new double[cells * cells * 4];
        var i = 0;
        for (var row = -half; row <= half; row++)
        for (var column = -half; column <= half; column++)
        {
            var sampleX = centerX + column * spacing;
            var sampleZ = centerZ + row * spacing;
            var wind = At(sampleX, sampleZ, seconds, strength);
            result[i++] = sampleX;
            result[i++] = sampleZ;
            result[i++] = wind.East;
            result[i++] = wind.North;
        }
        return result;
    }
}
