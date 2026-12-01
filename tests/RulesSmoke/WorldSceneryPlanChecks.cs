using Ultima.Terrain;

internal static class WorldSceneryPlanChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var log = WorldSceneryPlan.Settings("prop.log");
        check("The garden scatters each standard asset with its own count and limits",
            WorldSceneryPlan.Standard.Length == 6 && WorldSceneryPlan.Standard.All(id => WorldSceneryPlan.Settings(id).Length == WorldSceneryPlan.SettingsSize) &&
            log.SequenceEqual([14, .8, 1.3, 15, .4, .06, 6]) && WorldSceneryPlan.Settings("unknown").Length == 0 &&
            WorldSceneryPlan.SeedId("prop.log") == "glb-prop.log");
    }
}
