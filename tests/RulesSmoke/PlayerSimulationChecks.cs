using Ultima.Terrain;

// The player's state without a renderer: placement, support height and a recorded input replayed twice.
internal static class PlayerSimulationChecks
{
    private const double Step = 1d / 60;

    internal static void Run(Action<string, bool> check)
    {
        var body = new PlayerSimulation { Feet = 2 };
        body.Place(3, 4, 1);
        check("A placed player stands on the ground until its support is solved",
            body is { X: 3, Z: 4, Yaw: 1 } && Math.Abs(body.HeightOnGround((x, z) => x + z) - 7.03) < 1e-9);
        body.Feet = 5;
        check("A solved support replaces the ground height", body.HeightOnGround((_, _) => 0) == 5 && body.StandingHeight((_, _) => 0) == 5);
        body.Advance(3.5, 4, 1, .5);
        check("The velocity follows the distance covered", body is { VelocityX: 1, VelocityZ: 0 });
        body.Advance(9, 9, 0, 0);
        check("A step without time moves nothing", body is { X: 3.5, Z: 4, Yaw: 1 });
        body.Input[1] = 1;
        var moving = body.Moving;
        body.Frozen = true;
        check("A frozen player ignores the movement input", moving && !body.Moving && body.Axis(1) == 0);

        var first = Replay();
        var second = Replay();
        check("The same recorded input ends at the same place",
            first.X == second.X && first.Z == second.Z && first.Yaw == second.Yaw && double.Hypot(first.X, first.Z) > 1);
        PlayerReplayChecks.Run(check);
    }

    // Walk, turn, run and reverse on level ground.
    private static PlayerSimulation Replay()
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);
        var movement = new PlayerMovement(1.75, .41, .03);
        var body = new PlayerSimulation();
        for (var frame = 0; frame < 240; frame++)
        {
            body.Input[0] = frame is >= 60 and < 120 ? 1 : 0;
            body.Input[1] = frame < 60 ? 1 : frame >= 200 ? -1 : frame >= 120 ? 1 : 0;
            body.Input[6] = frame is >= 120 and < 200 ? 1 : 0;
            var pose = movement.Advance(body.X, body.HeightOnGround((_, _) => 0), body.Z, body.Yaw, 0, 1, body.Input[0], body.Input[1],
                body.Input[2], body.Input[3], body.Input[6] != 0, Step, surface, volumes, false);
            body.Advance(pose.X, pose.Z, double.IsFinite(pose.Yaw) ? pose.Yaw : body.Yaw, Step);
        }
        return body;
    }
}
