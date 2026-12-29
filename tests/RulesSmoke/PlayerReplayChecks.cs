using Ultima.Terrain;

// A recorded input replayed over the generated relief, each time in a new world and a new session.
// The jump's variation is part of the input, so both sessions draw it from the same seed.
// Every frame is compared bit by bit, so a difference that cancels out before the end still fails.
internal static class PlayerReplayChecks
{
    private const int Frames = 600;
    private const double Delta = 1d / 60;

    internal static void Run(Action<string, bool> check)
    {
        var first = Replay();
        var second = Replay();
        var byHand = Replay(byHand: true);
        var feet = first.Where((_, i) => i % 6 == 3).ToArray();
        var jump = first.Where((_, i) => i % 6 == 5).Max();
        var relief = feet.Max() - feet.Min();
        check($"The recorded walk climbs or descends the relief ({relief:F2} m) and jumps ({jump:F2} m)",
            first.All(double.IsFinite) && relief > .05 && jump > .1);
        check("The same input over uneven ground gives the same body on every frame",
            first.Select(BitConverter.DoubleToInt64Bits).SequenceEqual(second.Select(BitConverter.DoubleToInt64Bits)));
        check("The engine's whole frame gives the same body as its parts called in order",
            first.Select(BitConverter.DoubleToInt64Bits).SequenceEqual(byHand.Select(BitConverter.DoubleToInt64Bits)));
    }

    // Walk, turn, run and jump. Returns x, z, yaw, feet, standing height and jump height of each frame.
    private static double[] Replay(bool byHand = false)
    {
        var world = new WorldGround();
        var player = new PlayerSession(new Random(42));
        player.Configure(PlayerSession.DefaultBody, world.Surface);
        player.ResetPosture();
        player.UseNaturalGait();
        var body = new PlayerSimulation();
        body.Place(40, 40, 0);
        var states = new double[Frames * 6];
        double[] noObstacles = [];
        double phase = 0, weight = 0, clock = 0, speech = 0;
        for (var i = 0; i < Frames; i++)
        {
            if (i == 0) player.SetKey("KeyW", true);
            if (i == 180) player.SetKey("KeyD", true);
            if (i == 300) player.SetKey("KeyD", false);
            if (i % 200 == 100) player.SetKey("Space", true);
            if (i % 200 == 110) player.SetKey("Space", false);
            player.Input.Read(body.Input);
            if (i >= 360) body.Input[6] = 1;
            var solve = new PlayerBodyStep(phase, weight, clock, speech, 6,
                double.NaN, double.NaN, double.NaN, double.NaN, 0, 0, 0, 0);
            double[] frame;
            if (byHand)
            {
                var feet = body.HeightOnGround(world);
                var step = player.Step(world, body, null, 0, 1, Delta, false, noObstacles);
                var distance = step[3];
                body.Advance(step[0], step[1], step[2], Delta);
                frame = player.SolveBody(world, body, solve, feet, distance, Delta, false);
            }
            else frame = player.AdvanceFrame(world, body, null, solve, 0, 1, Delta, false, noObstacles)!;
            (phase, weight, clock, speech) = (frame[0], frame[1], frame[12], frame[13]);
            double[] state = [body.X, body.Z, body.Yaw, body.Feet, body.Standing, body.JumpHeight];
            state.CopyTo(states, i * 6);
        }
        return states;
    }
}
