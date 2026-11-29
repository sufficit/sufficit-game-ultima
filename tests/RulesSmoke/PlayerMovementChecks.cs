using Ultima.Terrain;

// Control response of the shared player movement on level ground.
internal static class PlayerMovementChecks
{
    private const double Step = 1d / 60;

    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);

        // Walk north until the pace settles, then hold east.
        var movement = new PlayerMovement(1.75, .41, .03);
        double x = 0, z = 0, yaw = 0;
        (double X, double Z, double Yaw, double Distance) Move(double keyX, double keyZ,
            double analogX = 0, double analogZ = 0, bool sprint = false)
        {
            var pose = movement.Advance(x, .03, z, yaw, 0, 1, keyX, keyZ, analogX, analogZ, sprint, Step,
                surface, volumes, false);
            (x, z) = (pose.X, pose.Z);
            if (double.IsFinite(pose.Yaw)) yaw = pose.Yaw;
            return pose;
        }
        for (var frame = 0; frame < 60; frame++) Move(0, 1);
        var cruise = Move(0, 1).Distance;
        var slowest = double.PositiveInfinity;
        var frames = 0;
        var arc = true;
        for (; frames < 60 && Math.Abs(yaw - Math.PI / 2) > 1e-9; frames++)
        {
            var previous = yaw;
            var pose = Move(1, 0);
            slowest = Math.Min(slowest, pose.Distance);
            arc &= pose.Yaw - previous <= PlayerMovement.WalkSteerRate * Step + 1e-9;
        }
        check("A quarter turn while walking follows an arc and keeps the pace",
            arc && frames is > 4 and < 12 && slowest > cruise * .9 && movement.PivotProgress < 0);

        // The same input from rest turns the heading at once.
        movement = new PlayerMovement(1.75, .41, .03);
        (x, z, yaw) = (0, 0, Math.PI / 2);
        var start = Move(1, 0);
        check("A standing start heads straight for the input", Math.Abs(start.Yaw - Math.PI / 2) < 1e-9 && start.Z == 0);

        // A reversal plants the feet for the pivot duration, then walks back.
        movement = new PlayerMovement(1.75, .41, .03);
        (x, z, yaw) = (0, 0, 0);
        for (var frame = 0; frame < 30; frame++) Move(0, 1);
        var turned = 0;
        Move(0, -1);
        while (movement.PivotProgress is >= 0 and < 1 && turned < 120) { Move(0, -1); turned++; }
        check("A reversal completes within the pivot duration",
            Math.Abs(turned * Step - PlayerMovement.PivotDuration) <= 2 * Step);

        // Cycles per second on the dressed avatar. The earlier calibration walked
        // 1.50 m/s on a 0.94 stride multiplier.
        double Cadence(double pace, double multiplier) => pace / (PlayerFootContacts.StrideLength * multiplier);
        var walkStride = PlayerFootContacts.StrideMultiplierAt(PlayerMovement.NaturalWalkSpeed, PlayerMovement.NaturalWalkSpeed, 4.15);
        check("A faster walk takes longer strides at a lower cadence",
            PlayerMovement.NaturalWalkSpeed > 1.5 && walkStride == PlayerFootContacts.WalkStride &&
            Cadence(PlayerMovement.NaturalWalkSpeed, walkStride) < Cadence(1.5, .94) &&
            PlayerFootContacts.StrideMultiplierAt(.4, PlayerMovement.NaturalWalkSpeed, 4.15) == PlayerFootContacts.ShuffleStride &&
            Math.Abs(PlayerFootContacts.StrideMultiplierAt(4.15, PlayerMovement.NaturalWalkSpeed, 4.15) - PlayerFootContacts.RunStride) < 1e-12);

        // Stick deflection selects the pace continuously.
        double Pace(double deflection, bool sprint = false)
        {
            movement = new PlayerMovement(1.75, .41, .03);
            (x, z, yaw) = (0, 0, 0);
            var distance = 0d;
            for (var frame = 0; frame < 90; frame++) distance = Move(0, 0, 0, deflection, sprint).Distance;
            return distance / Step;
        }
        var half = Pace(.5);
        var jog = Pace(.85);
        var full = Pace(1);
        check("Stick deflection blends from walking to running",
            Math.Abs(half - PlayerMovement.WalkSpeed * .5) < 1e-6 &&
            jog > PlayerMovement.WalkSpeed && jog < PlayerMovement.RunSpeed - .5 &&
            Math.Abs(full - PlayerMovement.RunSpeed) < 1e-6 &&
            Math.Abs(Pace(.5, sprint: true) - PlayerMovement.RunSpeed * .5) < 1e-6);
    }
}
