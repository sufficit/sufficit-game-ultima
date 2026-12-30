using Ultima.Terrain;

/// <summary>The frame pace the measurement panel shows: nearest rank over a sliding window, without reserving memory.</summary>
internal static class WorldFramePaceChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var pace = new WorldFramePace(100);
        check("A frame pace without frames has no percentile", double.IsNaN(pace.P95()));
        for (var i = 0; i < 100; i++) pace.Add(i < 5 ? 50 : 16);
        check("Five slow frames in a hundred stay outside the p95", pace.P95() == 16 && pace.Count == 100);
        for (var i = 0; i < 94; i++) pace.Add(16);
        for (var i = 0; i < 6; i++) pace.Add(50);
        check("Six slow frames in a hundred set the p95", pace.P95() == 50 && pace.Count == 100);
        for (var i = 0; i < 100; i++) pace.Add(16);
        pace.Add(double.NaN);
        check("Old frames leave the frame pace window", pace.P95() == 16 && pace.Count == 100);
        check("The frame total keeps counting past the window and skips invalid intervals", pace.Total == 300);

        check("A frame within the limit advances the world by its own time",
            WorldFramePace.Step(1d / 60) == 1d / 60 && WorldFramePace.Step(.05) == .05);
        check("A long pause advances the world by one limited step, and time never runs back",
            WorldFramePace.Step(3) == .05 && WorldFramePace.Step(-1) == 0);

        var before = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 1000; i++) pace.Add(16);
        check("Recording a frame interval reserves no memory", GC.GetAllocatedBytesForCurrentThread() == before);
    }
}
