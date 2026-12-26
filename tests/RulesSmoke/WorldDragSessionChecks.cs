using System.Numerics;
using Ultima.Terrain;

// Dragging without a renderer: the grip belongs to its session, and a drag step reserves no memory.
internal static class WorldDragSessionChecks
{
    private const double HalfX = .4, HalfZ = .35, Height = .7;

    internal static void Run(Action<string, bool> check)
    {
        var surface = new TerrainSurface(flatHeight: 0);
        var volumes = new TerrainVolumes(surface);
        var palette = new TerrainPalette(surface);
        var movement = new PlayerMovement(1.75, .5, .03);
        var posture = new PlayerPosture();
        var held = new WorldDragSession();
        var other = new WorldDragSession();
        double x = 0, z = -.85, loadX = 0, loadZ = 0, loadYaw = 0, pushed = 0, slid = 0;

        check("One player's grip leaves another player's hands free",
            held.TryBegin(20, 40, 0, 0, 0, x, z, 0, 0, -HalfZ) && held.Active && !other.Active && !other.End());
        held.HoldPalms(new WorldSlidingPalmContact(
            [-HalfX, 0, -HalfZ, HalfX, 0, -HalfZ, HalfX, Height, -HalfZ, -HalfX, Height, -HalfZ],
            [0, 1, 2, 0, 2, 3], Vector3.One, [-.15, .4, -HalfZ, .15, .4, -HalfZ]));
        double[] noObstacles = [];

        // One second each of push, slide to one side, pull and slide back.
        void Step(int index)
        {
            var phase = index / 60 % 4;
            double inputX = phase == 1 ? 1 : phase == 3 ? -1 : 0, inputZ = phase == 0 ? 1 : phase == 2 ? -1 : 0;
            // The view turns with the load, so each phase keeps its meaning on the held face.
            var (forwardX, forwardZ) = Math.SinCos(loadYaw);
            var frame = held.Move(movement, posture, surface, volumes, palette, .5, x, 0, z, loadX, loadZ, loadYaw,
                HalfX, HalfZ, Height, 0, forwardX, forwardZ, inputX, inputZ, 1d / 60, false, noObstacles);
            x += frame[0];
            z += frame[1];
            if (frame[11] != 0) slid += double.Hypot(frame[0], frame[1]);
            else
            {
                loadX += frame[4];
                loadZ += frame[5];
                loadYaw += frame[6];
                pushed += double.Hypot(frame[4], frame[5]);
            }
        }

        // One whole round first: the runtime compiles the step and the palms create the lists they keep.
        for (var i = 0; i < 240; i++) Step(i);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 240; i < 720; i++) Step(i);
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check("A held load is pushed, pulled and slid along without a renderer", pushed > .3 && slid > .3);
        check($"Eight seconds of dragging reserve no memory ({reserved} bytes)", reserved == 0);
        check("Releasing the load frees the session once", held.End() && !held.Active && !held.End());
        CheckImpacts(check, surface, volumes, palette);
    }

    // The load meets a wall squarely, then a post with one corner; both run the whole contact search every frame.
    private static void CheckImpacts(Action<string, bool> check, TerrainSurface surface, TerrainVolumes volumes, TerrainPalette palette)
    {
        var movement = new PlayerMovement(1.75, .5, .03);
        var posture = new PlayerPosture();
        var held = new WorldDragSession();
        // Minimum and maximum X, minimum and maximum Z, bottom and top, in metres.
        double[] wall = [-2, 2, .5, .9, 0, 1], post = [.3, .6, .5, .9, 0, 1];
        var began = held.TryBegin(20, 40, 0, 0, 0, 0, -.85, 0, 0, -HalfZ);
        int wallHits = 0, postTurns = 0;
        var furthest = 0d;

        void Push(double[] obstacle)
        {
            double x = 0, z = -.85, loadX = 0, loadZ = 0, loadYaw = 0;
            for (var i = 0; i < 60; i++)
            {
                var frame = held.Move(movement, posture, surface, volumes, palette, .5, x, 0, z, loadX, loadZ, loadYaw,
                    HalfX, HalfZ, Height, 0, 0, 1, 0, 1, 1d / 60, false, obstacle);
                x += frame[0];
                z += frame[1];
                loadX += frame[4];
                loadZ += frame[5];
                loadYaw += frame[6];
                if (obstacle == wall)
                {
                    if (held.Impact[0] != 0) wallHits++;
                    furthest = Math.Max(furthest, loadZ);
                }
                else if (frame[6] != 0) postTurns++;
            }
        }

        // One round first, for the runtime to compile both paths.
        Push(wall);
        Push(post);
        (wallHits, postTurns) = (0, 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var round = 0; round < 4; round++)
        {
            Push(wall);
            Push(post);
        }
        var reserved = GC.GetAllocatedBytesForCurrentThread() - before;
        check($"A pushed load stops at a wall ({wallHits} contacts, {furthest:0.000} m)",
            began && wallHits > 0 && furthest > .1 && furthest < .5 - HalfZ + .001);
        check($"A pushed load turns around a post at its corner ({postTurns} turns)", postTurns > 0);
        check($"Eight seconds of pushing against obstacles reserve no memory ({reserved} bytes)", reserved == 0);
    }
}
