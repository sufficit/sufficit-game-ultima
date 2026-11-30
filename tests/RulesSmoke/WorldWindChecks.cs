using Ultima.Terrain;

internal static class WorldWindChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var a = WorldWind.At(2, 3, 3600, .17);
        var b = WorldWind.At(42, -19, 3600, .17);
        var next = WorldWind.At(2.1, 3, 3600.2, .17);
        var clear = WorldWind.At(2, 3, 3600, .06);
        check("Local wind changes direction and strength across the garden",
            Math.Abs(Math.Atan2(a.East, a.North) - Math.Atan2(b.East, b.North)) > .05 &&
            Math.Abs(double.Hypot(a.East, a.North) - double.Hypot(b.East, b.North)) > .05);
        check("Local wind stays continuous during motion and increases in stronger weather",
            double.Hypot(next.East - a.East, next.North - a.North) < .5 &&
            double.Hypot(a.East, a.North) > double.Hypot(clear.East, clear.North));
        check("Calm profiles produce zero wind", WorldWind.At(2, 3, 3600, 0) == (0, 0));
        var quadrants = Enumerable.Range(0, 240).Select(i => WorldWind.At(0, 0, i * 10, .17))
            .Select(wind => (wind.East > 0, wind.North > 0)).Distinct().Count();
        check("The world wind can rotate through all compass quadrants", quadrants == 4);
        var canopy = WorldWind.SampleCanopy([2, 3, 42, -19], 3600, .17);
        check("Canopy sampling preserves position order and uses local wind",
            canopy.SequenceEqual([a.East, a.North, b.East, b.North]));
        var vectors = WorldWind.SampleRadar(2, 3, 3600, .17);
        var center = WorldWind.At(0, 0, 3600, .17);
        check("Wind radar vectors are world anchored and match the simulation",
            vectors.Length == 9 * 9 * 4 && vectors.AsSpan(40 * 4, 4).SequenceEqual([0, 0, center.East, center.North]) &&
            vectors.SequenceEqual(WorldWind.SampleRadar(-1, 1, 3600, .17)));
    }
}
