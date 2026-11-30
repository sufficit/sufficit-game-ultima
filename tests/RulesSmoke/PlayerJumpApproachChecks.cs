using Ultima.Terrain;

internal static class PlayerJumpApproachChecks
{
    private const double Step = 1d / 120;

    internal static void Run(Action<string, bool> check)
    {
        var stand = Jump(default);
        var walk = Jump(new(PlayerMovement.NaturalWalkSpeed, 0));
        var run = Jump(new(4.15, 0));
        const double grade = .15;
        var uphill = Jump(new(4.15, PlayerJumpApproach.MeasureGrade(0, -.5 * grade)));
        var downhill = Jump(new(4.15, PlayerJumpApproach.MeasureGrade(0, .5 * grade)));
        check("An approach raises the apex and the running jump covers more ground",
            stand.Range == 0 && run.Apex > walk.Apex && walk.Apex > stand.Apex && run.Range > walk.Range);
        check("The slope increases push-off uphill and extends flight downhill",
            uphill.Apex > run.Apex && downhill.Apex < run.Apex &&
            uphill.Range < run.Range && downhill.Range > run.Range);
        check("A discontinuous step contributes no slope impulse and the grade boost is bounded",
            PlayerJumpApproach.MeasureGrade(.42, 0) == 0 &&
            Math.Abs(new PlayerJumpApproach(4.15, .6).VerticalBoost - run.Boost - .38) < 1e-9);

        var flat = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(flat);
        var movement = new PlayerMovement(1.75, .41, .03) { NaturalGait = true };
        var approach = movement.JumpApproach(0, 0, .03, false, flat, volumes, false);
        double z = 0;
        for (var i = 0; i < 40; i++)
            z = movement.Advance(0, .03, z, 0, 0, 1, 0, 1, 0, 0, false, Step, flat, volumes, false).Z;
        var actual = movement.JumpApproach(0, z, .03, false, flat, volumes, false);
        flat.SetEdits([0, 0, 2, 4, .9]);
        var localSupport = flat.Height(0, 0) + .03;
        var sampledUphill = movement.JumpApproach(0, 0, localSupport, false, flat, volumes, false);
        var sampledPlatform = movement.JumpApproach(0, 0, localSupport + .30, false, flat, volumes, false);
        movement.SetAirborne(true);
        check("Only resolved grounded travel can contribute jump approach speed",
            approach == default && Math.Abs(actual.Speed - PlayerMovement.NaturalWalkSpeed) < 1e-9 &&
            actual.Grade == 0 && movement.JumpApproach(0, z, .03, false, flat, volumes, false) == default);
        check("The grade probe samples the real terrain behind the player and ignores separate platform support",
            sampledUphill.Grade > .20 && sampledPlatform.Grade == 0 && sampledUphill.Speed == sampledPlatform.Speed);
    }

    private static (double Apex, double Range, double Boost) Jump(PlayerJumpApproach approach)
    {
        var posture = new PlayerPosture(new Random(42));
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        posture.SetJumpInput(true);
        posture.SetJumpInput(false);
        double distance = 0, apex = 0;
        for (var frame = 0; frame < 240; frame++)
        {
            var airborne = posture.Airborne;
            if (airborne) distance += approach.Speed * Step;
            var support = distance * approach.Grade;
            posture.Advance(pose, support, double.PositiveInfinity, Step, 0, 0, approach: approach);
            if (airborne && !posture.Airborne) break;
            apex = Math.Max(apex, posture.FeetAt(support));
        }
        return (apex, distance, approach.VerticalBoost);
    }
}
