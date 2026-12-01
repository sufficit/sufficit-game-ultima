using Ultima.Terrain;

internal static class WorldHudChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("The radar covers the garden at 36 m and fits a room between 4 and 18 m",
            WorldHud.RadarRange(double.NaN) == 36 && Math.Abs(WorldHud.RadarRange(10) - 4.8) < 1e-12 &&
            WorldHud.RadarRange(2) == 4 && WorldHud.RadarRange(100) == 18);

        check("Bearings run clockwise from north and round to the nearest compass point",
            WorldHud.Bearing(0, 1) == 0 && WorldHud.Bearing(1, 0) == 90 && WorldHud.Bearing(-1, 0) == 270 &&
            WorldHud.Cardinal(22.5) == 1 && WorldHud.Cardinal(22.4) == 0 && WorldHud.Cardinal(350) == 0 &&
            WorldHud.Cardinal(180) == 4);

        Span<double> readings = stackalloc double[WorldHud.ReadingsSize];
        WorldHud.Readings(0, .5, -1, 3, 0, .4, double.NaN, readings);
        check("Garden readings give the sun bearing and elevation and an eastward wind",
            readings[0] == 36 && readings[1] == 180 && readings[2] == 30 && readings[3] == 4 &&
            readings[4] == 90 && readings[5] == 3 && readings[6] == 2 && readings[7] == 1);

        WorldHud.Readings(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, 20, readings);
        check("Indoors there is no sun, no wind and a room range",
            Math.Abs(readings[0] - 9.6) < 1e-12 && double.IsNaN(readings[1]) && readings[2] == -90 && readings[3] == -1 &&
            double.IsNaN(readings[4]) && readings[6] == -1 && readings[7] == 0);

        WorldHud.Readings(0, -.2, 1, .05, 0, 0, double.NaN, readings);
        check("A calm wind has no compass point or arrow and a set sun keeps a negative elevation",
            readings[6] == -1 && readings[7] == 0 && readings[2] < 0 && readings[3] == 0);

        // Three cells in a column: low ground, trail, then high ground across a contour.
        byte[] samples = new byte[WorldHud.RadarSamples * 3 * 2];
        samples[0] = 64;
        samples[WorldHud.RadarSamples * 2] = 100;
        samples[WorldHud.RadarSamples * 2 + 1] = 1;
        samples[WorldHud.RadarSamples * 4] = 129;
        var tile = new byte[samples.Length * 2];
        WorldHud.RadarTile(samples, tile);
        var trail = WorldHud.RadarSamples * 4;
        var high = WorldHud.RadarSamples * 8;
        check("The radar tile colours low ground dark, the trail earth and high ground light with a contour",
            tile[0] == 24 && tile[1] == 55 && tile[2] == 43 && tile[3] == 255 &&
            tile[trail] == 100 && tile[trail + 1] == 92 && tile[trail + 2] == 63 &&
            tile[high] == 81 && tile[high + 1] == 99 && tile[high + 2] == 59);

        var moved = WorldHud.RadarRefresh(13, -3.9, 8, 0, 100, 3000, out var centreX, out var centreZ);
        var still = WorldHud.RadarRefresh(9, 3.9, 8, 0, 100, 3000, out _, out _);
        var stale = WorldHud.RadarRefresh(9, 3.9, 8, 0, 3000, 3000, out _, out _);
        check("The radar tile follows an 8 m grid and refreshes every 3 s",
            moved && centreX == 16 && centreZ == 0 && !still && stale && WorldHud.RadarRefreshMs == 3000 &&
            WorldHud.TickMs == 200 && WorldHud.MarkerRange == 36);

        double[] cells = [0, 0, .05, 0, 9, 0, 3, 0, 18, 0, 0, -6, 27, 0, 12, 16];
        var arrows = WorldHud.WindArrows(cells);
        check("Wind arrows skip calm cells, keep unit directions and band light, moderate and strong wind",
            arrows.Length == 3 * WorldHud.ArrowStride &&
            arrows[0] == 9 && arrows[2] == 1 && arrows[4] == 7 && arrows[5] == 0 &&
            arrows[9] == -1 && arrows[10] == 10 && arrows[11] == 1 &&
            arrows[14] == .6 && arrows[16] == 14 && arrows[17] == 2);
    }
}
