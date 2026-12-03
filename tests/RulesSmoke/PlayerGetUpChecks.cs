using Ultima.Terrain;

// Standing up from lying plays the authored LayToIdle clip.
internal static class PlayerGetUpChecks
{
    internal static void Run(Action<string, bool> check)
    {
        CheckDescent(check, PlayerPosture.Kind.Crawling);
        CheckDescent(check, PlayerPosture.Kind.Lying);
        var posture = new PlayerPosture();
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        posture.Toggle(PlayerPosture.Kind.Lying);
        for (var i = 0; i < 90; i++) posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        var lying = pose[3] > .99;
        posture.Toggle(PlayerPosture.Kind.Lying);
        posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        var started = posture.GettingUp && pose[3] == 0 && posture.SpeedScale == 0;

        var layers = new PlayerAuthoredLayers();
        var early = layers.Advance(1d / 60, -1, posture, 0).ToArray();
        // Pelvis translation is the last three values: x, y, z in metres.
        var startHeight = early[^2];
        var frames = 0;
        while (posture.GettingUp && frames < 200)
        {
            posture.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
            frames++;
        }
        check("Standing up from lying plays the clip from the ground and ends free to walk",
            lying && started && early[0] == 1 && early[2] == 1 && startHeight < -.8 &&
            Math.Abs(early[^3]) < .01 && Math.Abs(early[^1]) < .01 &&
            Math.Abs(frames / 60d - PlayerPosture.GetUpDuration) < .05 && posture.SpeedScale == 1);

        var crawler = new PlayerPosture();
        crawler.Toggle(PlayerPosture.Kind.Crawling);
        for (var i = 0; i < 90; i++) crawler.Advance(pose, 0, double.PositiveInfinity, 1d / 60, 0, 0);
        crawler.Toggle(PlayerPosture.Kind.Crawling);
        check("Leaving a crawl keeps the blended stand", !crawler.GettingUp);
    }

    private static void CheckDescent(Action<string, bool> check, PlayerPosture.Kind kind)
    {
        var posture = new PlayerPosture();
        var pose = new double[PlayerPosture.ChannelCount];
        posture.Toggle(kind);
        double peakFlex = 0, previousTilt = 0, largestChange = 0;
        for (var frame = 0; frame < 100; frame++)
        {
            posture.Advance(pose, 0, 10, 1d / 60, 0, 0);
            if (pose[3] < .55) peakFlex = Math.Max(peakFlex, pose[4]);
            largestChange = Math.Max(largestChange, Math.Abs(pose[3] - previousTilt));
            previousTilt = pose[3];
        }
        check($"{kind} flexes before lying flat and extends the legs at rest",
            peakFlex > .55 && largestChange < .03 && pose[3] == 1 && pose[4] == 0);

        posture = new PlayerPosture();
        posture.Toggle(kind);
        for (var frame = 0; frame < 35; frame++) posture.Advance(pose, 0, 10, 1d / 60, 0, 0);
        double tilt = pose[3], flex = pose[4];
        posture.Toggle(kind);
        posture.Advance(pose, 0, 10, 1d / 60, 0, 0);
        check($"Interrupting {kind} reverses from the current bend",
            !posture.GettingUp && pose[3] < tilt && tilt - pose[3] < .03 && Math.Abs(pose[4] - flex) < .06);
    }
}
