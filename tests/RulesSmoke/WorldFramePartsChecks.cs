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
        var second = Stopwatch.Frequency;
        var peaks = new WorldFrameParts("a");
        void Spike(long at, long length) { peaks.Begin(at); peaks.Mark(0, at + length * ms); peaks.End(); }
        Spike(100 * second, 40);
        Spike(101 * second, 2);
        check("Frame parts: the peak keeps the slowest frame", Math.Abs(peaks.Peak(0, 102 * second) - 40) < 1e-6);
        Spike(116 * second, 3);
        check("Frame parts: the peak outlives half a window", Math.Abs(peaks.Peak(0, 117 * second) - 40) < 1e-6);
        Spike(132 * second, 1);
        check("Frame parts: an old peak leaves the window", Math.Abs(peaks.Peak(0, 133 * second) - 3) < 1e-6);
        check("Frame parts: without new frames the peak clears", peaks.Peak(0, 200 * second) == 0);
        var paused = new WorldFrameParts("a", "b");
        paused.Begin(300 * second);
        paused.Mark(0, 300 * second + 5 * ms);
        GC.Collect();
        paused.Mark(1, 300 * second + 50 * ms);
        paused.End();
        check("Frame parts: a collection counts in the part it interrupts", paused.PeakCollections(1, 301 * second) > 0);
        paused.Begin(302 * second);
        paused.Mark(1, 302 * second + 60 * ms);
        paused.End();
        check("Frame parts: a slower frame without a collection replaces the count", paused.PeakCollections(1, 303 * second) == 0);
        check("Frame parts: the counts leave the window with their peaks", paused.PeakCollections(0, 400 * second) == 0);
        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) { parts.Begin(); parts.Mark(1); parts.End(); }
        check("Frame parts: a frame reserves no memory", GC.GetAllocatedBytesForCurrentThread() == before);
    }
}
