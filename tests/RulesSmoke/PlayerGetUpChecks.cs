using Ultima.Terrain;

// Standing up from lying plays the authored LayToIdle clip.
internal static class PlayerGetUpChecks
{
    internal static void Run(Action<string, bool> check)
    {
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
}
