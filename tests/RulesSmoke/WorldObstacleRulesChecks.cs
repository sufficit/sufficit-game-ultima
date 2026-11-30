using Ultima.Terrain;

internal static class WorldObstacleRulesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Solid assets block with their own label and soft vegetation never blocks",
            WorldObstacleRules.Label("flora.pine", false) == "Pinheiro" &&
            WorldObstacleRules.Label("scenery.bush", true) is null &&
            WorldObstacleRules.Label("scenery.bush", false) is null &&
            WorldObstacleRules.IsSolid("prop.lantern") && !WorldObstacleRules.IsSolid("flora.fern"));
        check("Anything else blocks only when planted",
            WorldObstacleRules.Label("prop.table", true) == WorldObstacleRules.PlantedLabel &&
            WorldObstacleRules.Label("prop.table", false) is null);
        check("Only pines block at their trunk",
            WorldObstacleRules.TrunkScale("flora.pine") == .28 && WorldObstacleRules.TrunkScale("prop.log") == 0);

        check("Flat or thin objects make no circles",
            WorldObstacleRules.Circles(0, 0, 0, 1, 1, 0, .05, 0).Length == 0 &&
            WorldObstacleRules.Circles(0, 0, 0, .03, 1, 0, 1, 0).Length == 0);

        var round = WorldObstacleRules.Circles(2, 3, 0, .4, .4, 0, 1, 0);
        check("A round object is one circle at its centre", round is [2, 3, .4]);

        // A log 2 m long and 0.5 m wide along X: 0.75 m span, radius 0.25 m, so four circles from -0.75 to 0.75.
        var log = WorldObstacleRules.Circles(0, 0, 0, 1, .25, 0, .5, 0);
        check("An elongated object becomes a row of circles along its long side",
            log.Length == 12 && Math.Abs(log[0] + .75) < 1e-12 && Math.Abs(log[9] - .75) < 1e-12 && log[1] == 0 && log[2] == .25);
        var turned = WorldObstacleRules.Circles(0, 0, Math.PI / 2, 1, .25, 0, .5, 0);
        check("The row follows the object's yaw", Math.Abs(turned[0]) < 1e-12 && Math.Abs(turned[1] - .75) < 1e-12);
        var capped = WorldObstacleRules.Circles(0, 0, 0, 10, .1, 0, 1, 0);
        check("Very long objects stop at seven circles", capped.Length == WorldObstacleRules.MaximumCircles * 3);
        var trunk = WorldObstacleRules.Circles(0, 0, 0, 3, 3, 0, 8, .3);
        check("A fixed radius makes one circle whatever the bounds", trunk is [0, 0, .3]);
    }
}
