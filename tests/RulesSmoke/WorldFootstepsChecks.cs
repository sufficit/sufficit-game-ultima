using Ultima.Terrain;

internal static class WorldFootstepsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var steps = new WorldFootsteps(new Random(7));
        static double Ground(double x, double z) => 0;
        static double Dirt(double x, double y, double z) => .9;
        static (double, double) Wind(double x, double z) => (1, 0);
        double[] Touch(double x, double y, double z) => steps.Touch(1, x, y, z, 0, 1, 0, 0, Ground, Dirt, Wind);

        var first = Touch(0, 0, 0);
        var tooClose = Touch(0, 0, .3);
        var lifted = Touch(0, .2, .35);
        var print = Touch(0, 0, .4);
        check("A shoe prints only at touchdown after lifting or a long stride, never on the first sample",
            first.Length == 0 && tooClose.Length == 0 && lifted.Length == 0 && print.Length >= 14 &&
            Math.Abs(print[0] - .9 * .80) < 1e-12);
        check("The print is a 15 by 31 cm quad turned to the heading, just above the drawn ground",
            Math.Abs(print[1] - (-.075)) < 1e-12 && Math.Abs(print[3] - .555) < 1e-12 && Math.Abs(print[2] - .014) < 1e-12);
        var dust = (int)print[13];
        check("Dry dirt kicks dust that drifts with the wind", dust > 0 && print.Length == 14 + dust * 6 && print[17] > 0);

        var wet = new WorldFootsteps(new Random(7));
        wet.Touch(2, 0, 0, 0, 0, 1, 0, .9, Ground, Dirt, Wind);
        var muddy = wet.Touch(2, 0, 0, .6, 0, 1, 0, .9, Ground, Dirt, Wind);
        check("Rain keeps the print and stops the dust", muddy.Length == 14 && muddy[13] == 0);

        var grass = new WorldFootsteps(new Random(7));
        grass.Touch(3, 0, 0, 0, 0, 1, 0, 0, Ground, (_, _, _) => .2, Wind);
        check("Grass takes no print", grass.Touch(3, 0, 0, .6, 0, 1, 0, 0, Ground, (_, _, _) => .2, Wind).Length == 0);

        var atlas = TerrainTrackMasks.Rasterize();
        var heel = (100 * TerrainTrackMasks.Width * TerrainTrackMasks.Variants + 32) * 4 + 3;
        var corner = 3;
        check("The print atlas presses the heel and leaves the corners clear",
            atlas.Length == TerrainTrackMasks.Width * TerrainTrackMasks.Variants * TerrainTrackMasks.Height * 4 &&
            atlas[heel] > 40 && atlas[corner] == 0 && TerrainTrackMasks.Grain(3, 5, 1) is >= 0 and < 256);
    }
}
