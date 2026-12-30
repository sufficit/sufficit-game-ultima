using Ultima.Terrain;

// Which painted waters exist, their height and what floats on them are decided with no scene, page or graphics card.
internal static class WorldWatersChecks
{
    internal static void Run(Action<string, bool> check)
    {
        static WorldEditOp Water(string revision, double x, double z, double r, double dh = double.NaN) =>
            new("paint", x, z, r, dh, "water", double.NaN, double.NaN, double.NaN, [], revision, "{}");
        static double Ground(double x, double z) => 2;
        static bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;

        var waters = new WorldWaters();
        var surface = new TerrainSurface(flatHeight: 0);
        check("With no water things rest on the ground", waters.All.Count == 0 && waters.Float(0, 0, 2) == 2);

        waters.Sync([Water("1", 0, 0, 2), Water("2", 1, 0, 2, .5), Water("3", 9, 0, 0), Water("4", double.NaN, 0, 1)], surface, Ground);
        check("A water paint without a size or a place is no water",
            waters.All.Count == 2 && waters.All.ContainsKey("water:1") && waters.All.ContainsKey("water:2"));
        check("Water stands just above the ground", Near(waters.All["water:1"].Level, 2 + WorldWaters.Lift));
        check("A pond keeps its own height", Near(waters.All["water:2"].Level, 2.5));
        check("Water on flat ground is still", waters.All.Values.All(water => water.Still));
        check("Things float on the highest water over a point", Near(waters.Float(.5, 0, 2), 2.5));
        check("Beside the pond they float on the other water", Near(waters.Float(-1.5, 0, 2), 2 + WorldWaters.Lift));
        check("Outside the water they rest on the ground", waters.Float(-2, 0, 2) == 2 && waters.Float(0, 5, 2) == 2);
        check("Ground above the water stays above it", waters.Float(.5, 0, 3) == 3);

        var river = new WorldWater("water:9", Water("9", 0, 0, 3), 2, .6, -.3);
        var (east, north) = river.Drift(0, 0, 1);
        check("Ripples are sampled against the current", Near(east, -.2) && Near(north, .1));
        (east, north) = river.Drift(-.9, .95, 1);
        check("The ripples start over after a whole repeat", Near(east, -.1) && Near(north, .05));
        check("Still water keeps its ripples in place", (river with { East = 0, North = 0 }).Drift(.25, .5, 1) == (.25, .5));
        check("Ripples keep their size on a larger water", Near(river.RippleRepeat, 2));

        surface.SetEdits([0, 2, 0, 5, 1]);
        waters.Sync([Water("1", 0, 0, 2)], surface, Ground);
        check("Water leaves with its paint", waters.All.Count == 1 && waters.All.ContainsKey("water:1"));
        check("Water on a slope flows downhill", !waters.All["water:1"].Still && waters.All["water:1"].East < 0);
    }
}
