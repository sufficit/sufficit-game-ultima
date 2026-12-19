using Ultima.Terrain;

internal static class WorldLanternChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Span<double> settings = stackalloc double[WorldLanterns.SettingsSize];
        WorldLanterns.Settings(double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, settings);
        check("Absent lantern parameters take the model defaults and leave lumens unset",
            settings[0] == 1.4 && settings[1] == 0xffab4d && settings[2] == 1.05 && double.IsNaN(settings[3]) &&
            settings[4] == 0 && settings[5] == 1);
        WorldLanterns.Settings(9, -5, 7, 9000, 99, 4, settings);
        check("Lantern parameters stay within the model ranges",
            settings[0] == 5 && settings[1] == 0 && settings[2] == 3 && settings[3] == 5000 && settings[4] == 40 && settings[5] == 1);

        var nominal = 1.05 * 4 * Math.PI;
        check("Lumens map to the nominal intensity, scale below it and reach the cap at 5000 lm",
            Math.Abs(WorldLanterns.Intensity(nominal, 0) - 1.05) < 1e-12 &&
            Math.Abs(WorldLanterns.Intensity(nominal / 2, 0) - .525) < 1e-12 &&
            Math.Abs(WorldLanterns.Intensity(5000, 0) - WorldLanterns.MaximumIntensity) < 1e-12 &&
            WorldLanterns.Intensity(double.NaN, .7) == .7);

        check("Lantern light scale follows the daylight between its night and day figures",
            WorldLanterns.Scale(40, 8, 0, 3.17) == 40 && WorldLanterns.Scale(40, 8, 1, 3.17) == 8 &&
            Math.Abs(WorldLanterns.Scale(40, 8, .5, 3.17) - 24) < 1e-12 && WorldLanterns.Scale(40, 8, -1, 3.17) == 40 &&
            WorldLanterns.Scale(40, 8, 2, 3.17) == 8);
        // A 1 m post hangs its light at 1.17 m: by day a sixth of the candela keeps the same light at its foot; night is unchanged.
        var shortPost = 8 * (1.17 / WorldLanterns.DayLightHeight) * (1.17 / WorldLanterns.DayLightHeight);
        check("By day a shorter post gets proportionally less light and by night the same",
            Math.Abs(WorldLanterns.Scale(40, 8, 1, 1.17) - shortPost) < 1e-12 && WorldLanterns.Scale(40, 8, 0, 1.17) == 40 &&
            WorldLanterns.Scale(40, 8, 1, 5.17) == 8);

        double[] near = [1, 1], far = [10, 10];
        check("A lantern shines when enabled and lit, without a sensor or with an avatar within reach",
            WorldLanterns.Active(1, double.NaN, 1, 0, 0, 0, far) &&
            WorldLanterns.Active(1, double.NaN, 1, 2, 0, 0, near) &&
            !WorldLanterns.Active(1, double.NaN, 1, 2, 0, 0, far) &&
            !WorldLanterns.Active(0, double.NaN, 1, 0, 0, 0, near) &&
            !WorldLanterns.Active(1, double.NaN, 0, 0, 0, 0, near));

        // Three lanterns: one above reach height, two at the same distance; the lower order wins the tie.
        double[] lanterns = [0, 3, 1, 0, 1, 0, 0, 2, -1, 0, 0, 1];
        check("The player switches the nearest lantern within reach, the lowest order on a tie",
            WorldLanterns.Nearest(0, 0, 0, lanterns) == 2 &&
            WorldLanterns.Nearest(5, 0, 5, lanterns) == -1);
    }
}
