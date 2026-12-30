namespace Ultima.Terrain;

// Boot prints and dust on the exposed dirt (moved from game-path-effects.js). A shoe stamps the rendered ground only at
// touchdown: it must have lifted or travelled far enough since the last print, stand within a band around the drawn
// ground and land on dirt. Dry dirt then kicks a little dust that the wind carries at a fraction of its speed.
internal sealed class WorldFootsteps(Random? random = null)
{
    private const double TrackHalfWidth = .075, TrackHalfLength = .155, TrackLift = .014;
    private readonly Random _random = random ?? Random.Shared;
    private readonly Dictionary<int, (double X, double Z, bool Lifted)> _planted = [];
    internal const double DefaultIntensity = .42, DefaultSpread = .38, DefaultVariation = .65;
    private double _intensity = DefaultIntensity, _spread = DefaultSpread, _variation = DefaultVariation;

    // Settings already clamped by WorldDustSettings or by the browser controls.
    internal void ConfigureDust(double intensity, double spread, double variation) =>
        (_intensity, _spread, _variation) = (intensity, spread, variation);

    /// <summary>
    /// Handles one shoe sample. <paramref name="ground"/> gives the drawn ground height, <paramref name="coverage"/> the
    /// dirt share at a ground point and <paramref name="wind"/> the east and north wind there. Returns nothing without a
    /// print; otherwise [opacity, four corners as x, y, z, dust count, then x, y, z, dx, dy, dz per dust particle].
    /// </summary>
    internal double[] Touch(int shoe, double x, double y, double z, double east, double north, double wetness, double rain,
        Func<double, double, double> ground, Func<double, double, double, double> coverage, Func<double, double, (double East, double North)> wind)
    {
        var hasPrevious = _planted.TryGetValue(shoe, out var previous);
        var travel = hasPrevious ? Math.Sqrt((x - previous.X) * (x - previous.X) + (z - previous.Z) * (z - previous.Z)) : double.PositiveInfinity;
        if (travel < .12) return [];
        var floor = ground(x, z);
        // Elevated surfaces and airborne feet cannot stamp the rendered terrain.
        if (y > floor + .105)
        {
            if (hasPrevious) _planted[shoe] = previous with { Lifted = true };
            return [];
        }
        if (y < floor - .12) return [];
        // Prefer touchdown; the longer interval also supports rigs with a low swing phase.
        if (hasPrevious && travel < (previous.Lifted ? .28 : .52)) return [];
        _planted[shoe] = (x, z, false);
        if (!hasPrevious) return [];
        var dirt = coverage(x, floor, z);
        if (dirt < .65) return [];

        var result = new List<double> { dirt * (.80 + wetness * .14) };
        foreach (var (across, forward) in (ReadOnlySpan<(int, int)>)[(-1, 1), (1, 1), (1, -1), (-1, -1)])
        {
            var px = x + north * across * TrackHalfWidth + east * forward * TrackHalfLength;
            var pz = z - east * across * TrackHalfWidth + north * forward * TrackHalfLength;
            result.AddRange([px, ground(px, pz) + TrackLift, pz]);
        }
        var countAt = result.Count;
        result.Add(0);
        var dryness = 1 - Math.Max(rain, wetness);
        if (dryness >= .32 && _intensity > 0)
        {
            var (windEast, windNorth) = wind(x, z);
            Kick(result, x, z, windEast, windNorth, dryness * dirt, ground);
        }
        result[countAt] = (result.Count - countAt - 1) / 6;
        return [.. result];
    }

    // Dust spreads on a golden-angle spiral around the print; ground drag carries it at 44% of the wind.
    private void Kick(List<double> result, double x, double z, double east, double north, double dryness, Func<double, double, double> ground)
    {
        var count = (int)Math.Floor(3 * dryness * (1 + (_random.NextDouble() * 2 - 1) * _variation) + .5);
        var rotation = _variation != 0 ? _random.NextDouble() * Math.PI * 2 : 0;
        for (var i = 0; i < count; i++)
        {
            var angle = rotation + i * 2.39996323;
            var distance = _spread * Math.Sqrt((i + .5 + (_random.NextDouble() - .5) * _variation) / count);
            double dx = Math.Cos(angle) * distance, dz = Math.Sin(angle) * distance;
            double px = x + dx, pz = z + dz;
            result.AddRange([px, ground(px, pz) + .045, pz,
                east * .44 + dx * .55, .20 + (_random.NextDouble() - .5) * .22 * _variation, north * .44 + dz * .55]);
        }
    }
}
