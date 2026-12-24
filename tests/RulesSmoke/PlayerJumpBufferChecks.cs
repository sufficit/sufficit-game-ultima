using Ultima.Terrain;

// The jump press waits briefly for the feet (PlayerPosture.JumpBufferTime), counted in the posture's own time.
internal static class PlayerJumpBufferChecks
{
    private const double Step = 1d / 120, NoCeiling = double.PositiveInfinity;

    internal static void Run(Action<string, bool> check)
    {
        // Takeoffs in five seconds. The second press comes while falling, the first time its rule accepts the height.
        static int Takeoffs(Func<double, bool> pressWhileFalling, bool clear = false)
        {
            var posture = new PlayerPosture(new Random(42));
            Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
            posture.SetJumpInput(true);
            posture.SetJumpInput(false);
            var takeoffs = 0;
            var airborne = false;
            var pressed = false;
            for (var frame = 0; frame < 600; frame++)
            {
                posture.Advance(pose, 0, NoCeiling, Step, 0, 0);
                if (posture.Airborne && !airborne) takeoffs++;
                airborne = posture.Airborne;
                if (pressed || !airborne || posture.VerticalSpeed >= 0 || !pressWhileFalling(pose[1])) continue;
                pressed = true;
                posture.SetJumpInput(true);
                posture.SetJumpInput(false);
                if (clear) posture.CancelJumpInput();
            }
            return takeoffs;
        }

        check("The press window is a short one, within the range the input rules recommend",
            0 < PlayerPosture.JumpBufferTime && PlayerPosture.JumpBufferTime <= .2);
        check("A press shortly before landing jumps on touchdown, once", Takeoffs(height => height < .04) == 2);
        check("A press early in the fall expires instead of jumping on landing", Takeoffs(height => height > .5) == 1);
        check("Clearing the controls drops the buffered press", Takeoffs(height => height < .04, clear: true) == 1);

        // Apex of the standing jump at four frame rates. The flight follows the exact kinematics of the launch, so
        // only the sampling of the apex changes with the frame rate.
        var lowest = double.PositiveInfinity;
        var highest = 0d;
        Span<double> apexPose = stackalloc double[PlayerPosture.ChannelCount];
        foreach (var rate in new[] { 30, 60, 120, 144 })
        {
            var posture = new PlayerPosture(new Random(42));
            apexPose.Clear();
            posture.SetJumpInput(true);
            posture.SetJumpInput(false);
            var apex = 0d;
            for (var frame = 0; frame < rate; frame++)
            {
                posture.Advance(apexPose, 0, NoCeiling, 1d / rate, 0, 0);
                apex = Math.Max(apex, apexPose[1]);
            }
            lowest = Math.Min(lowest, apex);
            highest = Math.Max(highest, apex);
        }
        check("The jump height is the same from 30 to 144 FPS",
            lowest is > .60 and < .65 && highest - lowest < .005);
    }
}
