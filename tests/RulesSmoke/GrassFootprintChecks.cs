using Ultima.Terrain;

internal static class GrassFootprintChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var dry = new GrassFootprints();
        var wet = new GrassFootprints();
        double[] foot = [0.08, 0.03, 0.08, 0, 1];
        const int origin = -8;
        const int center = 8 * GrassFootprints.Side + 8;
        static double Ground(double x, double z) => 0;

        var pixels = dry.Update(origin, origin, 0, 0, foot, Ground);
        check("A grounded shoe compresses the turf with a localized footprint",
            pixels[center] == 255 && pixels[center + 1] > 0 && pixels[center + 4] == 0);
        wet.Update(origin, origin, 0, 1, foot, Ground);
        var dryAfter = dry.Update(origin, origin, 1, 0, [], Ground)[center];
        var wetAfter = wet.Update(origin, origin, 1, 1, [], Ground)[center];
        check("Wet grass keeps its footprint longer than dry grass", wetAfter > dryAfter && dryAfter > 0);
        check("Both grass footprints recover fully", dry.Update(origin, origin, 1, 0, [], Ground)[center] == 0 &&
            wet.Update(origin, origin, 5.1, 1, [], Ground)[center] == 0);
        foot[1] = 0.4;
        check("Airborne or elevated shoes leave no footprint", dry.Update(origin, origin, 0, 0, foot, Ground).All(value => value == 0));
        foot[1] = 0.03;
        dry.Update(origin, origin, 0, 0, foot, Ground);
        var moved = dry.Update(origin + 1, origin, 0, 0, [], Ground);
        check("Grid scrolling preserves the footprint in world space", moved[center - 1] == 255 && moved[center + 5] == 0);
        check("Pressure outside the rolling grid is removed", dry.Update(16, 16, 0, 0, [], Ground).All(value => value == 0));
    }
}
