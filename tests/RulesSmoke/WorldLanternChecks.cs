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
        // A 1 m post hangs its light at 1.17 m: the candela drops with the square of the height ratio by day and by night,
        // so the foot of every post gets the same light (the renderer falls with the square of the distance).
        var ratio = (1.17 / WorldLanterns.ReferenceHeight) * (1.17 / WorldLanterns.ReferenceHeight);
        check("A shorter post gets proportionally less light by day and by night",
            Math.Abs(WorldLanterns.Scale(40, 8, 1, 1.17) - 8 * ratio) < 1e-12 &&
            Math.Abs(WorldLanterns.Scale(40, 8, 0, 1.17) - 40 * ratio) < 1e-12 &&
            Math.Abs(WorldLanterns.Scale(40, 8, .5, 1.17) - 24 * ratio) < 1e-12 && WorldLanterns.Scale(40, 8, 1, 5.17) == 8 &&
            WorldLanterns.Scale(40, 8, 0, -1) == 0);

        // The garden's lantern lights use the scene candela. On ground of albedo 0.45 the strongest lantern the model allows
        // (5000 lm) stays at the foot of any post under the 0.76 from which the renderer's tone mapper turns a colour
        // towards white; the 40 of 2026-12-19 put a 2000 lm lantern on a 1 m post at ten times that limit.
        var white = .76 * Math.PI / .45;
        check("The strongest lantern lights the foot of any post below the tone mapper's white",
            WorldLanterns.FootIrradiance(WorldLanterns.MaximumIntensity, .67) < white &&
            WorldLanterns.FootIrradiance(WorldLanterns.MaximumIntensity, WorldLanterns.ReferenceHeight) < white &&
            WorldLanterns.FootIrradiance(WorldLanterns.MaximumIntensity, 5.17) < white &&
            Math.Abs(WorldLanterns.FootIrradiance(WorldLanterns.MaximumIntensity, .67) -
                WorldLanterns.FootIrradiance(WorldLanterns.MaximumIntensity, WorldLanterns.ReferenceHeight)) < 1e-9);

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
