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
        double x = 0, z = -.85, loadX = 0, loadZ = 0, pushed = 0, slid = 0;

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
            var frame = held.Move(movement, posture, surface, volumes, palette, .5, x, 0, z, loadX, loadZ, 0,
                HalfX, HalfZ, Height, 0, 0, 1, inputX, inputZ, 1d / 60, false, noObstacles);
            x += frame[0];
            z += frame[1];
            if (frame[11] != 0) slid += Math.Abs(frame[0]);
            else
            {
                loadX += frame[4];
                loadZ += frame[5];
                pushed += Math.Abs(frame[5]);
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
    }
}
