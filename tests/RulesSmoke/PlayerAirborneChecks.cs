using Ultima.Terrain;

internal static class PlayerAirborneChecks
{
    private const double Step = 1d / 60;

    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);
        var movement = new PlayerMovement(1.75, .41, .03);
        double x = 0, z = 0, yaw = 0;
        (double X, double Z, double Yaw, double Distance) Move(double keyX, double keyZ,
            double y = .03, double dt = Step, bool sprint = false, double aim = double.NaN)
        {
            var result = movement.Advance(x, y, z, yaw, 0, 1, keyX, keyZ, 0, 0, sprint, dt,
                surface, volumes, false, aim);
            (x, z) = (result.X, result.Z);
            if (double.IsFinite(result.Yaw)) yaw = result.Yaw;
            return result;
        }

        movement.SetAirborne(true);
        var vertical = Move(1, 1, y: .5, sprint: true);
        check("A stationary jump cannot acquire horizontal speed from the controls",
            vertical.Distance == 0 && Math.Abs(vertical.Yaw - Math.PI / 4) < 1e-9);

        movement.ResetAirborne();
        (x, z, yaw) = (0, 0, 0);
        for (var i = 0; i < 45; i++) Move(0, 1);
        var launch = z;
        movement.SetAirborne(true);
        var flight = Move(1, 0, y: .5, sprint: true);
        movement.SpeedScale = 0;
        movement.Stop();
        var aimed = Move(0, -1, y: .5, dt: 2 * Step, aim: Math.PI);
        check("Movement conserves launch speed and heading while facing and posture change",
            x == 0 && Math.Abs(z - launch - PlayerMovement.WalkSpeed * 3 * Step) < 1e-9 &&
            Math.Abs(flight.Yaw - Math.PI / 2) < 1e-9 && aimed.Yaw == Math.PI && movement.PivotProgress < 0);
        movement.SetAirborne(false);
        movement.SpeedScale = 1;
        var ground = Move(1, 0, aim: Math.PI / 2);
        check("Ground steering applies again on landing", ground.X > 0 && ground.Z == aimed.Z);

        movement.ResetAirborne();
        (x, z, yaw) = (0, 0, 0);
        for (var i = 0; i < 30; i++) Move(0, 1);
        var wall = z + .4;
        movement.SetSolidBoxes([-1, 1, 0, 2, wall, wall + .1]);
        movement.SetAirborne(true);
        for (var i = 0; i < 10; i++) Move(0, 1, y: .5);
        var blocked = z;
        var above = Move(1, 0, y: 2.1);
        check("A thin wall stops airborne travel and clearing it cannot restore lost momentum",
            blocked > wall - .27 && blocked < wall - .24 && above.Distance == 0);

        var posture = new PlayerPosture();
        Span<double> pose = stackalloc double[PlayerPosture.ChannelCount];
        posture.Advance(pose, 1, double.PositiveInfinity, Step, 0, 0);
        posture.Advance(pose, .92, double.PositiveInfinity, Step, 0, 0);
        var normalStep = !posture.Airborne;
        posture.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
        check("A ledge starts gravity at the previous support height while small steps stay grounded",
            normalStep && posture.Airborne && pose[1] > .9 && posture.VerticalSpeed < 0);
        posture.Toggle(PlayerPosture.Kind.Crouching);
        posture.Advance(pose, 0, double.PositiveInfinity, Step, 0, 0);
        check("The player can tuck in the air without resetting the fall",
            posture.Target == PlayerPosture.Kind.Crouching && pose[2] > 0 && posture.Airborne);
    }
}
