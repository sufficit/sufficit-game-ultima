using Ultima.Terrain;

// Authored pose data and the dance posture.
internal static class PlayerPoseChecks
{
    internal static void Run(Action<string, bool> check)
    {
        Span<double> frame = stackalloc double[PlayerAuthoredPoses.Stride];
        Span<double> next = stackalloc double[PlayerAuthoredPoses.Stride];
        foreach (var clip in new[] { PlayerAuthoredPoses.CrouchIdle, PlayerAuthoredPoses.Dance })
        {
            var unit = true;
            var seam = 0d;
            var largestStep = 0d;
            var steps = clip.Frames * 4;
            for (var i = 0; i <= steps; i++)
            {
                PlayerAuthoredPoses.Sample(clip, clip.Duration * i / steps, frame);
                PlayerAuthoredPoses.Sample(clip, clip.Duration * (i + 1) / steps, next);
                for (var joint = 0; joint < PlayerAuthoredPoses.Joints.Length; joint++)
                {
                    var o = joint * 4;
                    var length = Math.Sqrt(frame[o] * frame[o] + frame[o + 1] * frame[o + 1] + frame[o + 2] * frame[o + 2] + frame[o + 3] * frame[o + 3]);
                    unit &= Math.Abs(length - 1) < 1e-9;
                    var dot = Math.Abs(frame[o] * next[o] + frame[o + 1] * next[o + 1] + frame[o + 2] * next[o + 2] + frame[o + 3] * next[o + 3]);
                    var angle = 2 * Math.Acos(Math.Min(1, dot));
                    largestStep = Math.Max(largestStep, angle);
                    if (i == steps) seam = Math.Max(seam, angle);
                }
            }
            check($"{clip.Name} samples unit rotations for every joint", unit && PlayerAuthoredPoses.Joints.Length == 18);
            check($"{clip.Name} loops without a jump at the seam",
                largestStep < .35 && seam < .35 && clip.Frames == (int)Math.Round(clip.Duration * clip.Rate));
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

        posture.Toggle(PlayerPosture.Kind.Crouching);
        for (var i = 0; i < 60; i++) posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        check("Crouching drives the authored crouch weight", posture.CrouchAmount > .99 && posture.DanceAmount < .01);
    }
}
