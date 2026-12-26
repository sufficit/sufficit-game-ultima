using System.Diagnostics;
using Ultima.Terrain;

/// <summary>The time of each part of a frame in the measurement panel: smoothing, repeated marks and no memory reserved.</summary>
internal static class WorldFramePartsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var parts = new WorldFrameParts("a", "b", "c");
        var ms = Stopwatch.Frequency / 1000;
        void Frame()
        {
            parts.Begin(1000 * ms);
            parts.Mark(0, 1002 * ms);
            parts.Mark(1, 1005 * ms);
            parts.Mark(0, 1006 * ms);
            parts.End();
        }
        Frame();
        check("Frame parts: a new frame weighs a tenth, repeated marks add up", Math.Abs(parts[0] - .3) < 1e-9 && Math.Abs(parts[1] - .3) < 1e-9);
        for (var i = 0; i < 300; i++) Frame();
        check("Frame parts: steady frames settle on their time, an unmarked part stays at zero", Math.Abs(parts[0] - 3) < 1e-6 && Math.Abs(parts[1] - 3) < 1e-6 && parts[2] == 0);
        check("Frame parts: the total is the sum of the parts", Math.Abs(parts.Total - 6) < 1e-6);
        for (var i = 0; i < 300; i++) { parts.Begin(0); parts.End(); }
        check("Frame parts: a part that stops running fades out", parts.Total < 1e-6);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) { parts.Begin(); parts.Mark(1); parts.End(); }
        check("Frame parts: a frame reserves no memory", GC.GetAllocatedBytesForCurrentThread() == before);
    }
}
