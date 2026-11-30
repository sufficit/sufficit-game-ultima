using Ultima.Terrain;

// Authored pose data and the dance posture.
internal static class PlayerPoseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Span<double> frame = stackalloc double[PlayerAuthoredPoses.Stride];
        Span<double> next = stackalloc double[PlayerAuthoredPoses.Stride];
        foreach (var clip in new[] { PlayerAuthoredPoses.CrouchIdle, PlayerAuthoredPoses.CrouchFwd, PlayerAuthoredPoses.Dance,
            PlayerAuthoredPoses.IdleTalking, PlayerAuthoredPoses.IdleFoldArms, PlayerAuthoredPoses.IdleNo, PlayerAuthoredPoses.Yes,
            PlayerAuthoredPoses.FarmHarvest, PlayerAuthoredPoses.FarmPlantSeed })
        {
            // Clips named _Loop wrap to their first frame. One-shot clips hold their last frame.
            var loops = clip.Name.EndsWith("_Loop", StringComparison.Ordinal);
            var unit = true;
            var seam = 0d;
            var largestStep = 0d;
            var steps = clip.Frames * 4;
            for (var i = 0; i <= steps; i++)
            {
                PlayerAuthoredPoses.Sample(clip, clip.Duration * i / steps, frame, loops);
                PlayerAuthoredPoses.Sample(clip, clip.Duration * (i + 1) / steps, next, loops);
                for (var joint = 0; joint < PlayerAuthoredPoses.Joints.Length; joint++)
                {
                    var o = joint * 4;
                    var length = Math.Sqrt(frame[o] * frame[o] + frame[o + 1] * frame[o + 1] + frame[o + 2] * frame[o + 2] + frame[o + 3] * frame[o + 3]);
                    unit &= Math.Abs(length - 1) < 1e-9;
                    var dot = Math.Abs(frame[o] * next[o] + frame[o + 1] * next[o + 1] + frame[o + 2] * next[o + 2] + frame[o + 3] * next[o + 3]);
                    var angle = 2 * Math.Acos(Math.Min(1, dot));
                    // The last sample wraps to the first frame, which only loops must match.
                    if (i < steps) largestStep = Math.Max(largestStep, angle);
                    if (i == steps) seam = Math.Max(seam, angle);
                }
            }
            check($"{clip.Name} samples unit rotations for every joint", unit && PlayerAuthoredPoses.Joints.Length == 18);
            // The generated duration has millisecond precision, so the frame count can differ by one rounding.
            check($"{clip.Name} moves smoothly and loops without a jump at the seam",
                largestStep < .35 && (!loops || seam < .35) && Math.Abs(clip.Frames - clip.Duration * clip.Rate) < 1);
        }

        // The rest frame of the crouch keeps the pelvis lower than standing.
        PlayerAuthoredPoses.Sample(PlayerAuthoredPoses.CrouchIdle, 0, frame);
        check("The crouch clip lowers the pelvis", frame[^2] < -.25);

        var posture = new PlayerPosture();
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        posture.Toggle(PlayerPosture.Kind.Dancing);
        for (var i = 0; i < 60; i++) posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        var dancing = posture.DanceAmount > .99 && posture.SpeedScale == 1 && posture.CanBalance;
        posture.StopDancing();
        for (var i = 0; i < 60; i++) posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        check("Dancing blends in, keeps movement available and blends out when the player walks",
            dancing && posture.Target == PlayerPosture.Kind.Standing && posture.DanceAmount < .01);

        CheckGestures(check);

        var seated = new PlayerPosture();
        Span<double> seat = stackalloc double[PlayerPosture.ChannelCount];
        seated.Toggle(PlayerPosture.Kind.Sitting);
        for (var i = 0; i < 120; i++) seated.Advance(seat, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        var joints = seat[PlayerPosture.JointsStart..];
        check("Sitting writes the procedural seat targets for both legs",
            joints[2] == 1 && joints[4] == 1 && Math.Abs(joints[5 + 4] + 1.42) < 1e-9 && Math.Abs(joints[5 + 6 + 5] - 2.42) < 1e-9 &&
            Math.Abs(joints[0] - .16) < 1e-9);

        posture.Toggle(PlayerPosture.Kind.Crouching);
        for (var i = 0; i < 60; i++) posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        check("Crouching drives the authored crouch weight and the clip's pelvis depth",
            posture.CrouchAmount > .99 && posture.DanceAmount < .01 && Math.Abs(pose[2] - PlayerPosture.CrouchDepth) < .005);
    }

    private static void CheckGestures(Action<string, bool> check)
    {
        var gestures = new PlayerGestures();
        var order = new List<string>();
        for (var press = 0; press < 5; press++)
        {
            gestures.Next();
            order.Add(gestures.Active ? gestures.Shown!.Name : "none");
        }
        check("H cycles folded arms, talking, yes and no, then none",
            order.SequenceEqual(["Idle_FoldArms_Loop", "Idle_Talking_Loop", "Yes", "Idle_No_Loop", "none"]));

        gestures.Reset();
        gestures.Next();
        for (var i = 0; i < 60; i++) gestures.Advance(1d / 60, allowed: true);
        var shown = gestures.Weight > .99;
        for (var i = 0; i < 60; i++) gestures.Advance(1d / 60, allowed: false);
        check("A gesture blends in and ends when the player moves", shown && !gestures.Active && gestures.Shown is null);

        gestures.Reset();
        gestures.Next();
        gestures.Next();
        gestures.Next();
        for (var i = 0; i < 240; i++) gestures.Advance(1d / 60, allowed: true);
        check("Yes plays once and returns to standing", !gestures.Active && gestures.Weight == 0);
    }
}
