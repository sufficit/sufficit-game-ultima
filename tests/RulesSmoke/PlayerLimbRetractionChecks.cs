using Ultima.Terrain;

internal static class PlayerLimbRetractionChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Span<double> pose = stackalloc double[PlayerLimbRetraction.ArmAttemptSize];
        PlayerLimbRetraction.Arm(0, 2, .4, .3, pose);
        var first = (pose[0], pose[1], pose[2]);
        PlayerLimbRetraction.Arm(PlayerLimbRetraction.ArmAttempts - 1, 1, .4, -.3, pose);
        check("An overlapping arm first keeps its reach and bends the elbow, then hangs relaxed",
            first == (.4, .3, -.9) && pose[0] == 0 && pose[1] == -.055 && pose[2] == 0 &&
            PlayerLimbRetraction.ArmAttempts == 4);

        PlayerLimbRetraction.Arm(1, 2, .4, .3, pose);
        check("A half retraction keeps half the shoulder offset from the relaxed roll",
            Math.Abs(pose[0] - .2) < 1e-12 && Math.Abs(pose[1] - (.055 + (.3 - .055) * .5)) < 1e-12 && pose[2] == -.55);

        PlayerLimbRetraction.Pair(0, 1, pose);
        var left = (pose[0], pose[1], pose[2]);
        PlayerLimbRetraction.Pair(1, 2, pose);
        check("Two arms yield together toward their own relaxed sides",
            left == (0, -.055, -.25) && pose[0] == 0 && pose[1] == .055 && pose[2] == 0 &&
            PlayerLimbRetraction.PairAttempts == 2);

        check("Only a lifted, travelling foot shortens its step",
            PlayerLimbRetraction.CanShorten(.3, .05) && PlayerLimbRetraction.CanShorten(-.3, .05) &&
            !PlayerLimbRetraction.CanShorten(.3, .01) && !PlayerLimbRetraction.CanShorten(.02, .05));
        check("Shortened steps keep 65 %, 35 %, then none of the stride",
            PlayerLimbRetraction.StepAttempts == 3 && PlayerLimbRetraction.StepScale(0) == .65 &&
            PlayerLimbRetraction.StepScale(2) == 0);

        var ahead = PlayerLimbRetraction.SoleCentre(1, 2, 0, -1, .09, .01, .3, .05, 0);
        var turned = PlayerLimbRetraction.SoleCentre(0, 0, Math.PI / 2, 1, .09, 0, .3, .05, 0);
        check("The shortened sole sits beside the body, ahead by the stride and the shoe offset",
            Math.Abs(ahead.X - .92) < 1e-12 && Math.Abs(ahead.Z - 2.35) < 1e-12 &&
            Math.Abs(turned.X - .35) < 1e-12 && Math.Abs(turned.Z + .09) < 1e-12);
    }
}
