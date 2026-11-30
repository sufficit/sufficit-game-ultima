using Ultima.Terrain;

// Support under the soles from uploaded obstacle triangles, moved from the browser into C#.
internal static class PlayerStepSurfaceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // A 1 m square slab from x and z 0 to 1, with its top at 0.3 m, as two triangles.
        var surfaces = new PlayerStepSurfaces();
        surfaces.Set([0, 1, 0, 1, 0, .3, 2, 0, .3, 0, 1, .3, 0, 1, .3, 1, 0, .3, 0, 1, .3, 1, 0, .3, 1]);
        static bool CanStep(double minY, double maxY, double ground) => maxY > ground && maxY - ground <= .41;
        const double reach = .42;
        var centre = surfaces.At(.5, .5, 0, double.NaN, 1.75, reach, CanStep);
        var beside = surfaces.At(-.1, .5, 0, double.NaN, 1.75, reach, CanStep);
        // Facing +X, the toe 0.19 m ahead reaches the slab before the sole centre does.
        var toe = surfaces.At(-.1, .5, 0, Math.PI / 2, 1.75, reach, CanStep);
        var tooHigh = surfaces.At(.5, .5, -.5, double.NaN, 1.75, reach, CanStep);
        check("The sole finds the slab top, its toe reaches the edge first, and a high top is not a step",
            Math.Abs(centre - .3) < 1e-6 && beside == 0 && Math.Abs(toe - .3) < 1e-6 && tooHigh == -.5);
    }
}
