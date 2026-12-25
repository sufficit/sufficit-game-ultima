using Ultima.Terrain;

#pragma warning disable CA1416 // Only the plain C# side of the browser exports runs here, never the JavaScript interop.

// The player's whole step as a view calls it (input, walk, facing, gait, support, jump and camera), without a renderer.
// It must reserve no memory per frame; counted, not timed, so a loaded machine cannot change the result.
internal static class PlayerStepBudgetChecks
{
    internal static void Run(Action<string, bool> check)
    {
        BrowserExports.Reset(true);
        BrowserExports.ConfigurePlayer("null");
        BrowserExports.UseNaturalGait();
        var body = new PlayerSimulation();
        var camera = new PlayerCameraRig();
        PlayerCameraReach reach = static (_, _, _, _, _, _, length) => length;
        double[] noObstacles = [];
        double phase = 0, weight = 0, clock = 0, speech = 0, highest = 0;
        var frames = 0;
        BrowserExports.ApplyPlayerInputKey("KeyW", true);

        void Step()
        {
            const double delta = 1d / 60;
            if (frames++ % 180 == 60) BrowserExports.ApplyPlayerInputKey("Space", true);
            else if (frames % 180 == 70) BrowserExports.ApplyPlayerInputKey("Space", false);
            BrowserExports.ReadPlayerInput(body);
            var feet = body.HeightOnGround(BrowserExports.Height);
            var step = BrowserExports.StepPlayer(body, null, camera.ForwardX, camera.ForwardZ, delta, false, noObstacles);
            var distance = step[3];
            body.Advance(step[0], step[1], step[2], delta);
            var frame = BrowserExports.SolvePlayerBody(body, new(phase, weight, clock, speech, 6,
                double.NaN, double.NaN, double.NaN, double.NaN, 0, 0, 0, 0), feet, distance, delta, false);
            (phase, weight, clock, speech) = (frame[0], frame[1], frame[12], frame[13]);
            highest = Math.Max(highest, body.JumpHeight);
            BrowserExports.AdvancePlayerCamera(body, camera, PlayerCameraRig.MaxZoom, delta);
            BrowserExports.SolvePlayerCamera(body, camera, reach);
        }

        // Four seconds first: the runtime compiles the step and the objects create the buffers they keep.
        for (var i = 0; i < 240; i++) Step();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) Step();
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check("The player's whole step walks and jumps without a renderer",
            double.Hypot(body.X, body.Z) > 5 && highest > .1 && double.IsFinite(body.Feet));
        check($"Ten seconds of the player's whole step reserve no memory ({reserved} bytes)", reserved == 0);
        BrowserExports.ApplyPlayerInputKey("KeyW", false);
    }
}

#pragma warning restore CA1416
