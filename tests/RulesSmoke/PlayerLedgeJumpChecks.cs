using Ultima.Terrain;

// A press made just after the support leaves the feet still jumps (PlayerPosture.CoyoteTime), counted in the
// posture's own time. Channel 1 is the height above the support.
internal static class PlayerLedgeJumpChecks
{
    private const double Step = 1d / 120, Gravity = PlayerSegmentMass.Gravity;
    // Metres of edge: the support is this high, then the floor.
    private const double Edge = 1;

    internal static void Run(Action<string, bool> check)
    {
        // Walks off the edge. Frame 0 of the fall is the one whose support is the floor. `load` presses jump that
        // many frames before the edge, while the character still stands on it; `pressFrame` presses it before that
        // frame of the fall.
        (int Launches, int Launch, double[] Feet) WalkOff(double step, int pressFrame = -1, int load = 0,
            double ceiling = double.PositiveInfinity, PlayerPosture? posture = null, Action<PlayerPosture, int>? before = null)
        {
            posture ??= new PlayerPosture(new Random(42));
            Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
            for (var frame = 0; frame < 12; frame++)
            {
                if (frame == 12 - load) Press(posture);
                posture.Advance(pose, Edge, ceiling, step, 0, 0);
            }
            var feet = new double[(int)Math.Ceiling(3 / step)];
            var (launches, launch, rising) = (0, -1, false);
            for (var frame = 0; frame < feet.Length; frame++)
            {
                before?.Invoke(posture, frame);
                if (frame == pressFrame) Press(posture);
                posture.Advance(pose, 0, ceiling, step, 0, 0);
                feet[frame] = posture.FeetAt(0);
                // Only a jump rises: the walk-off starts the fall at rest.
                if (posture.Airborne && posture.VerticalSpeed > 0 && !rising)
                    (launches, launch) = (launches + 1, launch < 0 ? frame : launch);
                rising = posture.VerticalSpeed > 0;
            }
            return (launches, launch, feet);
        }

        static void Press(PlayerPosture posture)
        {
            posture.SetJumpInput(true);
            posture.SetJumpInput(false);
        }

        check("The ledge window is short, within the range the input rules recommend, and no longer than the press buffer",
            PlayerPosture.CoyoteTime >= .06 && PlayerPosture.CoyoteTime <= .15
            && PlayerPosture.CoyoteTime <= PlayerPosture.JumpBufferTime);

        var passive = WalkOff(Step);
        var saved = WalkOff(Step, 6);
        check("A press shortly after walking off a ledge jumps at once, from where the fall has taken the feet",
            passive.Launches == 0 && passive.Feet[^1] == 0 && saved.Launches == 1 && saved.Launch == 6
            && saved.Feet[6] > passive.Feet[6] && saved.Feet[6] - passive.Feet[5] is > 0 and < .06
            && passive.Feet[5] < Edge - .005 && saved.Feet.Max() - passive.Feet[5] is > .58 and < .67);

        check("A press one frame after the window does not jump", WalkOff(Step, 13).Launches == 0);

        var rates = 0;
        foreach (var rate in new[] { 30, 50, 60, 120, 144 })
        {
            var last = (int)Math.Floor(PlayerPosture.CoyoteTime * rate + 1e-9);
            var inside = WalkOff(1d / rate, last);
            if (inside.Launches == 1 && inside.Launch == last && WalkOff(1d / rate, last + 1).Launches == 0) rates++;
        }
        check("The window holds whole frames from 30 to 144 FPS: the press at 0.10 s counts, the next frame does not",
            rates == 5);

        var onEdge = WalkOff(Step, 0);
        var loading = WalkOff(Step, load: 5);
        check("A press on the edge's own frame, or one already loading when the edge arrives, takes off from the edge",
            onEdge.Launches == 1 && onEdge.Launch == 0 && onEdge.Feet[0] > Edge
            && loading.Launches == 1 && loading.Launch == 0 && loading.Feet[0] > Edge);

        // Frames 8 and 11 are still inside the window's span: only the launch having closed it keeps them from
        // launching again.
        var again = WalkOff(Step, 6, before: (posture, frame) => { if (frame is 8 or 11 or 30) Press(posture); });
        check("A ledge jump is one jump: later presses in the same flight do not launch again",
            again.Launches == 1 && again.Launch == 6);

        // After a takeoff there is no ledge window. Presses in the first frames of the flight are buffered for
        // the touchdown, and the flight stays ballistic.
        var jumped = new PlayerPosture(new Random(42));
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        jumped.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
        Press(jumped);
        var (launches, rising, ballistic, airborneFrames) = (0, false, true, -1);
        for (var frame = 0; frame < 240; frame++)
        {
            if (jumped.Airborne) airborneFrames++;
            if (airborneFrames is 0 or 3 or 10) Press(jumped);
            var speed = jumped.VerticalSpeed;
            jumped.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
            if (rising && jumped.VerticalSpeed > 0)
                ballistic &= Math.Abs(jumped.VerticalSpeed - (speed - Gravity * Step)) < 1e-10;
            if (jumped.Airborne && jumped.VerticalSpeed > 0 && !rising) launches++;
            rising = jumped.VerticalSpeed > 0;
        }
        check("After a jump a press in the first frames of the flight is buffered, never a second launch",
            launches == 1 && ballistic && airborneFrames > 30);

        var cleared = WalkOff(Step, 3, before: (posture, frame) => { if (frame == 1) posture.CancelJumpInput(); });
        var crouched = new PlayerPosture(new Random(42));
        crouched.Toggle(PlayerPosture.Kind.Crouching);
        check("The ledge jump keeps the standing jump's rules: an open window, headroom above the feet and a standing target",
            cleared.Launches == 0 && WalkOff(Step, 2, ceiling: Edge + .02).Launches == 0
            && WalkOff(Step, 3, posture: crouched).Launches == 0);

        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);
        var movement = new PlayerMovement(1.75, .41, .03) { NaturalGait = true };
        var still = new PlayerMovement(1.75, .41, .03) { NaturalGait = true };
        double z = 0;
        for (var frame = 0; frame < 60; frame++)
            z = movement.Advance(0, .03, z, 0, 0, 1, 0, 1, 0, 0, false, Step, surface, volumes, false).Z;
        var grounded = movement.JumpApproach(0, z, .03, false, surface, volumes, false);
        movement.SetAirborne(true);
        check("The ledge jump keeps the travel of the last grounded step and probes no slope",
            Math.Abs(grounded.Speed - PlayerMovement.NaturalWalkSpeed) < 1e-9 && grounded.Grade == 0
            && movement.LedgeJumpApproach() == grounded
            && movement.JumpApproach(0, z, .03, false, surface, volumes, false) == default
            && still.LedgeJumpApproach() == default);
    }
}
