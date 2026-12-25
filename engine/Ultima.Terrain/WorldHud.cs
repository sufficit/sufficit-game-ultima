namespace Ultima.Terrain;

// World HUD policy: radar range, sun and wind readings, terrain tile colours and wind arrow bands.
// The browser only draws what these rules return.
internal static class WorldHud
{
    internal const double TickMs = 200;
    internal const double RadarGrid = 8;
    internal const double RadarRefreshMs = 3000;
    // Other avatars appear on the radar within the map range the game sets.
    internal static double MarkerRange => WorldRules.Current.MapRange;
    internal const int RadarSamples = 25;
    internal const int ReadingsSize = 8;
    internal const int ArrowStride = 6;
    private const double Degrees = 180 / Math.PI;

    // Half width of the radar in metres: the game's map range in the open world, a room fits 48% of its largest side.
    internal static double RadarRange(double roomSpan) =>
        double.IsNaN(roomSpan) ? MarkerRange : Math.Clamp(roomSpan * .48, 4, 18);

    // The terrain tile follows the player on an 8 m grid and refreshes every 3 s for edits to the ground.
    // Returns whether a new tile is due and its centre.
    internal static bool RadarRefresh(double x, double z, double lastX, double lastZ, double nowMs, double nextMs,
        out double centreX, out double centreZ)
    {
        centreX = Math.Floor(x / RadarGrid + .5) * RadarGrid;
        centreZ = Math.Floor(z / RadarGrid + .5) * RadarGrid;
        return centreX != lastX || centreZ != lastZ || nowMs >= nextMs;
    }

    // Compass bearing in degrees, clockwise from north.
    internal static double Bearing(double east, double north) =>
        (Math.Atan2(east, north) * Degrees + 360) % 360;

    // Index into the eight compass points, starting at north.
    internal static int Cardinal(double degrees) => (int)Math.Floor(degrees / 45 + .5) % 8;

    // [range, sun bearing, sun elevation, sun point, wind bearing, wind speed, wind point, wind arrow].
    // An absent sun or wind is NaN; the elevation is then -90 and the points -1. A calm wind has point -1.
    internal static void Readings(double sunX, double sunY, double sunZ, double windEast, double windNorth,
        double windStrength, double roomSpan, Span<double> result)
    {
        result[0] = RadarRange(roomSpan);
        if (double.IsNaN(sunY))
        {
            result[1] = double.NaN;
            result[2] = -90;
            result[3] = -1;
        }
        else
        {
            var bearing = Bearing(sunX, sunZ);
            result[1] = bearing;
            result[2] = Math.Floor(Math.Asin(Math.Clamp(sunY, -1, 1)) * Degrees + .5);
            result[3] = Cardinal(bearing);
        }

        if (double.IsNaN(windEast))
        {
            result[4] = result[5] = double.NaN;
            result[6] = -1;
            result[7] = 0;
            return;
        }
        var windBearing = Bearing(windEast, windNorth);
        var speed = Math.Sqrt(windEast * windEast + windNorth * windNorth);
        result[4] = windBearing;
        result[5] = speed;
        result[6] = speed < .1 ? -1 : Cardinal(windBearing);
        result[7] = windStrength > .001 ? 1 : 0;
    }

    // RGBA tile of the radar terrain from elevation and trail samples (see BrowserExports.SampleRadar).
    // Higher ground is lighter, an 8-unit contour step brightens the cell and the trail is earth coloured.
    internal static void RadarTile(ReadOnlySpan<byte> samples, Span<byte> rgba)
    {
        var cells = samples.Length / 2;
        for (var i = 0; i < cells; i++)
        {
            var raw = samples[i * 2];
            var offset = i * 4;
            rgba[offset + 3] = 255;
            if (samples[i * 2 + 1] != 0)
            {
                rgba[offset] = 100;
                rgba[offset + 1] = 92;
                rgba[offset + 2] = 63;
                continue;
            }
            var altitude = Math.Clamp((raw - 64) / 65.0, 0, 1);
            var contour = i >= RadarSamples && raw / 8 != samples[(i - RadarSamples) * 2] / 8 ? 8 : 0;
            rgba[offset] = Channel(24 + 49 * altitude + contour);
            rgba[offset + 1] = Channel(55 + 36 * altitude + contour);
            rgba[offset + 2] = Channel(43 + 16 * altitude);
        }
    }

    // Arrows for the wind radar cells ([x, z, east, north] each), skipping near calm cells.
    // Each arrow is [x, z, unit east, unit north, length, band]; bands 0 to 2 go from light to strong wind.
    internal static double[] WindArrows(ReadOnlySpan<double> cells)
    {
        var arrows = new List<double>(cells.Length / 4 * ArrowStride);
        for (var i = 0; i + 3 < cells.Length; i += 4)
        {
            var speed = Math.Sqrt(cells[i + 2] * cells[i + 2] + cells[i + 3] * cells[i + 3]);
            if (speed < .1) continue;
            arrows.Add(cells[i]);
            arrows.Add(cells[i + 1]);
            arrows.Add(cells[i + 2] / speed);
            arrows.Add(cells[i + 3] / speed);
            arrows.Add(4 + Math.Min(10, speed));
            arrows.Add(speed < 4 ? 0 : speed < 8 ? 1 : 2);
        }
        return [.. arrows];
    }

    // Same rounding as a canvas ImageData channel: clamp, then round half to even.
    private static byte Channel(double value) => (byte)Math.Round(Math.Clamp(value, 0, 255));
}
