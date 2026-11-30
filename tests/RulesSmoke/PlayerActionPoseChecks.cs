using Ultima.Terrain;

// Garden actions composed by the authored pose layers.
internal static class PlayerActionPoseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var layers = new PlayerAuthoredLayers();
        var posture = new PlayerPosture();
        check("The marker avatar keeps the procedural garden gesture", layers.BeginAction("dig", naturalGait: false) == 0);
        var gather = layers.BeginAction("gather", naturalGait: true);
        var dig = layers.BeginAction("dig", naturalGait: true);
        check("Gather and dig play the harvest and planting clips at the authored speed",
            Math.Abs(gather - PlayerAuthoredPoses.FarmHarvest.Duration / PlayerAuthoredLayers.ActionSpeed) < 1e-9 &&
            Math.Abs(dig - PlayerAuthoredPoses.FarmPlantSeed.Duration / PlayerAuthoredLayers.ActionSpeed) < 1e-9 &&
            layers.BeginAction("inspect", naturalGait: true) == 0);

        layers.BeginAction("dig", naturalGait: true);
        var start = layers.Advance(1d / 60, 0, posture, 0).ToArray();
        var middle = layers.Advance(1d / 60, .5, posture, 0).ToArray();
        check("Digging kneels at the marker with the legs and pelvis from the clip",
            start[0] == 0 && middle[0] == 1 && middle[1] == 1 && middle[2] == 1 && middle[^2] < -.4);
        var walking = layers.Advance(1d / 60, .5, posture, 1).ToArray();
        check("Walking during an action returns the legs to the contact solve", walking[0] == 1 && walking[2] == 0);
        var after = layers.Advance(1d / 60, -1, posture, 0);
        check("Ending the action clears the action layer", after[0] == 0 && after[2] == 0);
    }
}
