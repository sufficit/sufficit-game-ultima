using Ultima.Terrain;

// Jump phases of the player posture on level ground. Channel 1 is the height
// above the support, 2 the crouch depth, 6 the leg tuck and 10 the arm swing.
internal static class PlayerJumpChecks
{
    private const double Step = 1d / 120;

    internal static void Run(Action<string, bool> check)
    {
        PlayerAirborneChecks.Run(check);
        PlayerJumpPowerChecks.Run(check);
        PlayerJumpApproachChecks.Run(check);

        var posture = new PlayerPosture(new Random(42));
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        posture.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
        posture.SetJumpInput(true);
        posture.SetJumpInput(false);

        var loadedDip = 0d;
        var loadedArms = 0d;
        var frames = 0;
        while (!posture.Airborne && frames < 60)
        {
            posture.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
            if (posture.Airborne) break;
            frames++;
            loadedDip = Math.Max(loadedDip, pose[2]);
            loadedArms = Math.Max(loadedArms, pose[10]);
        }
        check("The legs load and the arms swing back before the feet leave the ground",
            Math.Abs(frames * Step - PlayerPosture.TakeoffDelay) <= 2 * Step && loadedDip > .10 && loadedArms > .15);

        double apex = 0, raisedArms = 0, risingTuck = 0, fallingTuck = 1, lastHeight = 0, landingArms = 0;
        var airFrames = 0;
        while (posture.Airborne && airFrames < 200)
        {
            posture.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
            if (!posture.Airborne) break;
            airFrames++;
            apex = Math.Max(apex, pose[1]);
            raisedArms = Math.Min(raisedArms, pose[10]);
            if (posture.VerticalSpeed > 0) risingTuck = Math.Max(risingTuck, pose[6]);
            else if (pose[1] < .12) fallingTuck = Math.Min(fallingTuck, pose[6]);
            lastHeight = pose[1];
            landingArms = pose[10];
        }
        check("The jump keeps its height and flight time",
            apex is > .60 and < .64 && Math.Abs(airFrames * Step - 2 * PlayerPosture.TakeoffSpeed / 9.8) < .03);
        check("The arms rise and the knees tuck in flight, then the legs open for the ground",
            raisedArms < -.6 && risingTuck > .6 && fallingTuck < .12 && lastHeight < .06);
        check("The arms are back at the sides before the landing", landingArms > -.1);

        var landingDip = 0d;
        var settle = 0;
        for (; settle < 240; settle++)
        {
            posture.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
            landingDip = Math.Max(landingDip, pose[2]);
            if (settle > 20 && pose[2] == 0 && pose[10] == 0) break;
        }
        check("The knees absorb the landing and the pose returns to standing",
            landingDip > .12 && settle * Step < 1.2 && pose[1] == 0 && pose[6] == 0 && posture.SpeedScale == 1);

        // Land on a 10 cm platform, let it settle, then walk off its edge.
        var ledge = new PlayerPosture(new Random(42));
        ledge.SetJumpInput(true);
        ledge.SetJumpInput(false);
        for (var i = 0; i < 360; i++) ledge.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0, .10);
        var onPlatform = !ledge.Airborne && ledge.HasElevatedFeet && pose[2] == 0;
        var stepDown = 0d;
        for (var i = 0; i < 120; i++)
        {
            ledge.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
            if (!ledge.Airborne) stepDown = Math.Max(stepDown, pose[2]);
        }
        check("A short drop flexes the knees less than a full jump", onPlatform && stepDown > 0 && stepDown < landingDip * .6);
    }
}
