using Ultima.Terrain;

internal static class PlayerJumpPowerChecks
{
    private const double Step = 1d / 120;
    private const double NoCeiling = double.PositiveInfinity;

    internal static void Run(Action<string, bool> check)
    {
        var tap = Jump(new PlayerPosture(new Random(42)), 0);
        var medium = Jump(new PlayerPosture(new Random(42)), .19);
        var held = Jump(new PlayerPosture(new Random(42)), 2);
        check("Button duration controls jump height, with a bounded automatic takeoff",
            tap.Height is > .60 and < .66 && tap.Height < medium.Height &&
            medium.Height < held.Height && held.Height is > .84 and < .92 &&
            held.LoadTime - PlayerPosture.MaxChargeTime <= Step);
        check("The launch impulse is frozen in flight even if the button is released and pressed again",
            held.FlightIsBallistic);
        var loaded = Jump(new PlayerPosture(new Random(42)) { JumpLoadScale = WorldCarry.JumpScale(.65) }, 2);
        check("A heavy load reduces launch height while keeping ballistic flight",
            loaded.Height < held.Height * .6 && loaded.FlightIsBallistic);

        var freshMid = PlayerPosture.LaunchSpeed(.5, 1, .5);
        var fatiguedMid = PlayerPosture.LaunchSpeed(.5, .2, .5);
        double Spread(double vigor) => PlayerPosture.LaunchSpeed(.5, vigor, 1) - PlayerPosture.LaunchSpeed(.5, vigor, 0);
        check("Lower vigor reduces the central jump power and widens its bounded variation",
            fatiguedMid < freshMid && Spread(.2) > 2 * Spread(1) &&
            PlayerPosture.LaunchSpeed(0, 0, 0) > 2);

        var posture = new PlayerPosture(new Random(42));
        PlayerJumpPowerChecks.Jump(posture, 2);
        var afterFirst = posture.JumpVigor;
        PlayerJumpPowerChecks.Jump(posture, 2);
        var afterSecond = posture.JumpVigor;
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        for (var i = 0; i < 12 * 120; i++) posture.Advance(pose, 0, NoCeiling, Step, 0, 0);
        check("Repeated strong jumps deplete vigor and time on the ground restores it",
            afterFirst < .85 && afterSecond < afterFirst && posture.JumpVigor == 1);

        posture.SetJumpInput(true);
        posture.Advance(pose, 0, NoCeiling, Step, 0, 0);
        posture.CancelJumpInput();
        for (var i = 0; i < 120; i++) posture.Advance(pose, 0, NoCeiling, Step, 0, 0);
        check("Clearing controls cancels a pending charge without spending vigor",
            !posture.Airborne && !posture.PreparingJump && posture.JumpVigor == 1);
    }

    private static (double Height, double LoadTime, bool FlightIsBallistic) Jump(PlayerPosture posture, double hold)
    {
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        posture.SetJumpInput(true);
        double height = 0, loaded = 0;
        bool ballistic = true, released = false;
        for (var frame = 0; frame < 240; frame++)
        {
            if (!released && frame * Step >= hold)
            {
                posture.SetJumpInput(false);
                released = true;
            }
            var flying = posture.Airborne;
            var speed = posture.VerticalSpeed;
            if (flying && frame % 2 == 0)
            {
                posture.SetJumpInput(false);
                posture.SetJumpInput(true);
            }
            posture.Advance(pose, 0, NoCeiling, Step, 0, 0);
            height = Math.Max(height, pose[1]);
            if (flying && posture.Airborne)
                ballistic &= Math.Abs(posture.VerticalSpeed - (speed - PlayerSegmentMass.Gravity * Step)) < 1e-10;
            if (flying && !posture.Airborne) break;
            if (!flying) loaded += Step;
        }
        posture.SetJumpInput(false);
        return (height, loaded, ballistic);
    }
}
