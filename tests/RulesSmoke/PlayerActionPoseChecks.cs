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
        // With a skin bind, each joint carries bind followed by delta, as the renderer's matrix product.
        var bind = System.Numerics.Quaternion.CreateFromYawPitchRoll(.4f, -.3f, .2f);
        Span<double> binds = stackalloc double[PlayerAuthoredPoses.Joints.Length * 4];
        binds.Fill(double.NaN);
        (binds[0], binds[1], binds[2], binds[3]) = (bind.X, bind.Y, bind.Z, bind.W);
        layers.SetBind(binds);
        layers.BeginAction("dig", naturalGait: true);
        var posed = layers.Advance(1d / 60, .5, posture, 0).ToArray();
        var delta = new System.Numerics.Quaternion((float)middle[3], (float)middle[4], (float)middle[5], (float)middle[6]);
        System.Numerics.Matrix4x4.Decompose(System.Numerics.Matrix4x4.CreateFromQuaternion(bind) *
            System.Numerics.Matrix4x4.CreateFromQuaternion(delta), out _, out var expected, out _);
        var dot = Math.Abs(expected.X * posed[3] + expected.Y * posed[4] + expected.Z * posed[5] + expected.W * posed[6]);
        check("The engine composes the skin bind with the clip delta like the renderer's matrices",
            dot > .9999 && middle[7] == posed[7] && middle[8] == posed[8]);
        var model = new Ultima.Models.Core.ActionClip(.6, .2, .5, [new("hit", .4, "collect")]);
        check("Action clips prefer the model package, fall back to the engine table and take the authored duration",
            PlayerActions.Resolve("dig", null, 0) == PlayerActions.Fallback["dig"] &&
            PlayerActions.Resolve("dig", model, 0) == model &&
            PlayerActions.Resolve("dig", null, 1.98)?.Duration == 1.98 &&
            PlayerActions.Resolve("dance", null, 0) is null);
        var after = layers.Advance(1d / 60, -1, posture, 0);
        check("Ending the action clears the action layer", after[0] == 0 && after[2] == 0);
    }
}
