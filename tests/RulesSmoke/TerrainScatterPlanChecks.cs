using Ultima.Terrain;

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
    }
}
