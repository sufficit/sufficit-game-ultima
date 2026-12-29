using System.Numerics;
using Ultima.Terrain;
using Ultima.Terrain.Graphics;

internal static class TerrainScatterPlanChecks
{
    internal static void Run(Action<string, bool> check)
    {
        // Values computed with the former JavaScript seedHash (FNV-1a over UTF-16 code units).
        check("Scatter seeds match the FNV-1a hash every client used",
            TerrainScatterPlan.SeedOf("tree.pine") == 639930031 && TerrainScatterPlan.SeedOf("glb-flora.fern") == 3475169426 &&
            TerrainScatterPlan.SeedOf("prop.lantern") == 531354690 && TerrainScatterPlan.SeedOf("ação") == 266193499);

        Span<double> plan = stackalloc double[TerrainScatterPlan.PlanSize];
        TerrainScatterPlan.Fill(plan, "tree", "tree.pine", 64, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, .12);
        check("Pines use their fixed budget, limits and single scale",
            plan[TerrainScatterPlan.Tree] == 1 && plan[TerrainScatterPlan.Budget] == 2400 && plan[TerrainScatterPlan.Total] == 64 &&
            plan[TerrainScatterPlan.MinRadius] == 6.5 && plan[TerrainScatterPlan.MaxScale] == .75 && plan[TerrainScatterPlan.Sink] == .12);

        TerrainScatterPlan.Fill(plan, "workshop", "prop.stump", double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN, double.NaN);
        check("Workshop scatters default to three slightly sunk items",
            plan[TerrainScatterPlan.Workshop] == 1 && plan[TerrainScatterPlan.Total] == 3 && plan[TerrainScatterPlan.Budget] == 120 &&
            plan[TerrainScatterPlan.MinScale] == .85 && plan[TerrainScatterPlan.MaxScale] == 1.25 && plan[TerrainScatterPlan.Sink] == .02);

        TerrainScatterPlan.Fill(plan, "instances", "glb-flora.fern", 80.5, double.NaN, double.NaN, 0, .7, double.NaN, -.25);
        check("Generic instances take their own scale and sink and fill the rest with defaults",
            plan[TerrainScatterPlan.Total] == 81 && plan[TerrainScatterPlan.Budget] == 3220 && plan[TerrainScatterPlan.MinRadius] == 5 &&
            double.IsPositiveInfinity(plan[TerrainScatterPlan.MaxAltitude]) && plan[TerrainScatterPlan.MaxSlope] == .6 &&
            plan[TerrainScatterPlan.MaxScale] == .7 && plan[TerrainScatterPlan.Sink] == -.25);

        // Scenery planted before the map's edits arrive must follow the ground they reshape.
        var surface = new TerrainSurface(flatHeight: 0);
        var set = new GraphicsScatterSet("fern:", "flora.fern", [new(0, -.1f, 0), new(40, -.1f, 0), new(1, .5f, 0)],
            [Quaternion.Identity, Quaternion.Identity, Quaternion.Identity], [Vector3.One, Vector3.One, Vector3.One]);
        set.Ground(surface.Height);
        set.Relocate("fern:2", new(1, .5f, 0), Quaternion.Identity);
        surface.SetEdits([0, 0, 0, 6, -2]);
        set.Ground(surface.Height);
        check("Scenery comes down with the lowered ground, keeping its sink", Math.Abs(set.Current.Translation(0).Y + 2.1) < 1e-4);
        check("Scenery away from the edit stays where it was", Math.Abs(set.Current.Translation(1).Y + .1) < 1e-4);
        check("An object a player put down keeps its height", set.Current.Translation(2).Y == .5f && set.IsMoved(2));
        surface.SetEdits([]);
        set.Ground(surface.Height);
        check("Undoing the edit brings the scenery back up", Math.Abs(set.Current.Translation(0).Y + .1) < 1e-4);

        // On a slope the whole foot must reach the ground, so the copy rests on the lowest point under it.
        var slope = new GraphicsScatterSet("mushroom:", "flora.mushroom", [new(1, .42f, 0), new(1, .3f, 0), new(1, .9f, 0)],
            [Quaternion.Identity, Quaternion.Identity, Quaternion.Identity], [Vector3.One, new(2), Vector3.One], foot: .2);
        slope.Ground((x, _) => .4 * x);
        check("A plant on a slope rests on the lowest ground under its foot", Math.Abs(slope.Current.Translation(0).Y - .32) < 1e-4);
        check("A larger, sunk copy keeps its sink below its own foot", Math.Abs(slope.Current.Translation(1).Y - .14) < 1e-4);
        slope.Relocate("mushroom:2", new(1, .9f, 0), Quaternion.Identity);
        slope.Ground((x, _) => .4 * x - 1);
        check("A plant on a slope follows the ground when it is lowered", Math.Abs(slope.Current.Translation(0).Y + .68) < 1e-4);
        check("A plant a player left well above a slope keeps its height", slope.Current.Translation(2).Y == .9f);
        slope.Relocate("mushroom:2", new(1, .48f, 0), Quaternion.Identity);
        slope.Settle((x, _) => .4 * x);
        check("A plant a player put down on a slope settles on the lowest ground under its foot",
            Math.Abs(slope.Current.Translation(2).Y - .32) < 1e-4 && slope.IsMoved(2));
        slope.Settle((x, _) => .4 * x);
        check("Settling again changes nothing", Math.Abs(slope.Current.Translation(2).Y - .32) < 1e-4);
        slope.Settle((x, _) => .4 * x + 1);
        check("A plant a player put down in a tunnel stays under the ground", Math.Abs(slope.Current.Translation(2).Y - .32) < 1e-4);

        check("A placed object rests on the lowest ground within its reach, or under its centre without one",
            Math.Abs(GraphicsScatterSet.Lowest((x, z) => .4 * x + z, 1, 2, .2) - 2.2) < 1e-9 &&
            GraphicsScatterSet.Lowest((x, z) => .4 * x + z, 1, 2, 0) == 2.4);

        var stem = new Sufficit.Graphics.Mesh();
        stem.Primitives.Add(new Sufficit.Graphics.MeshPrimitive { Positions = [new(.1f, 0, 0), new(0, 0, -.05f), new(.6f, 1, 0)] });
        check("A plant's foot is measured where it touches the ground, not at its crown",
            Math.Abs(GraphicsScatterSet.FootOf(stem) - .1) < 1e-6);
    }
}
