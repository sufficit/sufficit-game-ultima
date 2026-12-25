using Ultima.Terrain;

// The engine's frame step (input, movement, posture with a jump every three seconds, legs, remote avatars, camera and a held object)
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
        var rig = new PlayerCameraRig();
        var body = new PlayerSimulation();
        PlayerCameraReach reach = static (_, _, _, _, _, _, length) => length;
        var lift = new WorldCarry();
        lift.TryBegin(1, 1, 50);
        var held = new PlayerCarry(.2, .1, .5, 0);
        held.Take(0, 0, 0, 0);
        var input = new PlayerInput();
        var avatars = new PlayerRemoteAvatars(surface, .03, .82, .39, .06, .16, .05);
        avatars.Add(7, 4, 2, .03, 2, 0);
        avatars.Target(7, 0, 0, 0);
        // Buffers created once, outside the counted frames.
        var pose = new double[PlayerPosture.ChannelCount];
        var orbit = new double[12];
        var keys = new double[7];
        var gait = new double[12];
        var feet = new double[10];
        var legs = new double[9];
        var legInput = new double[2 * PlayerLegRotations.InputStride];
        var legRotations = new double[2 * PlayerLegRotations.OutputStride];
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
            PlayerPose.Animate(gait, gait[0], 1, 0, .03, 1d / 60, 1, false, false, 0, 0, 0);
            PlayerPose.FootTargets(feet, 0, gait[0], gait[1], 1.8, .077, .06);
            PlayerPose.SolveLegs(legs, 0, .03, 1d / 60, .03, .77, .364, .051,
                feet[0], feet[1], 0, false, feet[4], feet[5], 0, false, feet[8], feet[9]);
            for (var leg = 0; leg < 2; leg++)
            {
                var o = leg * PlayerLegRotations.InputStride;
                (legInput[o], legInput[o + 1], legInput[o + 2]) = (legs[1 + leg * 3], legs[2 + leg * 3], legs[3 + leg * 3]);
                (legInput[o + 6], legInput[o + 7]) = (.364, .364);
            }
            PlayerLegRotations.Write(legInput, legRotations, 2);
            avatars.Tick(1d / 60, x, z);
            camera.Advance(orbit, rig.Alpha, rig.Beta, rig.Radius, 40, 1d / 60, false, keys[4], keys[5], 0, 0, 0, .03);
            body.Advance(x, z, yaw, 1d / 60);
            rig.Take(orbit, .03);
            rig.Solve(body, 1.6, reach);
            lift.Advance(1d / 60, held.Pose);
            held.Advance(lift, 1d / 60);
            held.Close(0, .07, .385, yaw, .19);
            held.Hold(x, 1, z, yaw);
        }
        // Four seconds first: the runtime compiles the step and the objects create the buffers they keep.
        for (var i = 0; i < 240; i++) Step();
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 600; i++) Step();
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"Ten seconds of the engine's frame step reserve no memory ({reserved} bytes)", reserved == 0);
    }
}
