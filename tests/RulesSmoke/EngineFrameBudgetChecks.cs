using Ultima.Terrain;

// The engine's frame step (input, movement, posture with a jump every three seconds, remote avatars and camera)
// reserves no memory: on the garbage collected runtime every object a frame creates is work a later frame has to do.
// Counted, not timed, so a loaded machine cannot change the result.
internal static class EngineFrameBudgetChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);
        var movement = new PlayerMovement(1.75, .41, .03);
        var posture = new PlayerPosture(new Random(42));
        var camera = new PlayerCamera();
        var input = new PlayerInput();
        var avatars = new PlayerRemoteAvatars(surface, .03, .82, .39, .06, .16, .05);
        avatars.Add(7, 4, 2, .03, 2, 0);
        avatars.Target(7, 0, 0, 0);
        // Buffers created once, outside the counted frames.
        var pose = new double[PlayerPosture.ChannelCount];
        var orbit = new double[12];
        var keys = new double[7];
        input.SetKey("KeyW", true);
        double x = 0, z = 0, yaw = 0;
        var frame = 0;
        void Step()
        {
            if (frame++ % 180 == 0)
            {
                posture.SetJumpInput(true);
                posture.SetJumpInput(false);
            }
            input.Read(keys);
            var step = movement.Advance(x, .03, z, yaw, 0, 1, keys[0], keys[1], keys[2], keys[3], keys[6] == 1, 1d / 60,
                surface, volumes, false);
            (x, z) = (step.X, step.Z);
            if (double.IsFinite(step.Yaw)) yaw = step.Yaw;
            posture.Advance(pose, .03, double.PositiveInfinity, 1d / 60, 0, 0);
            avatars.Tick(1d / 60, x, z);
            camera.Advance(orbit, 0, 1.12, 7.5, 40, 1d / 60, false, keys[4], keys[5], 0, 0, 0, .03);
        }
        // Four seconds first: the runtime compiles the step and the objects create the buffers they keep.
        for (var i = 0; i < 240; i++) Step();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) Step();
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"Ten seconds of the engine's frame step reserve no memory ({reserved} bytes)", reserved == 0);
    }
}
