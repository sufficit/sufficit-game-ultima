using Ultima.Terrain;

// Ported from tests/graphics-budget.test.mjs when the controllers moved to C#.
internal static partial class WorldFramePacingChecks
{
    internal static void Run(Action<string, bool> check)
    {
        check("Economy targets 30 active and 15 idle draws per second",
            WorldGraphicsBudget.ActiveFrameMs == 1000.0 / 30 && WorldGraphicsBudget.IdleFrameMs == 1000.0 / 15);

        var economy = new WorldGraphicsBudget();
        var economyFrames = Frames((now, interval, submit) => economy.Sample(now, interval, submit));
        var scales = new List<double>();
        foreach (var (interval, count) in new[] { (60.0, 25), (60, 5), (60, 40), (34, 190), (34, 85), (34, 250) })
        {
            economyFrames(interval, count, 4);
            scales.Add(economy.Scale);
        }
        check("The economy resolution drops under sustained pressure and recovers gradually",
            scales.SequenceEqual([1, .85, .70, .70, .85, 1]));

        var reset = new WorldGraphicsBudget();
        for (var i = 0; i < 30; i++) reset.Sample(i * 60, 60, 6);
        var before = reset.Scale;
        reset.Reset();
        reset.Sample(10000, 1000, 28);
        check("Reset drops stale timings while keeping the selected scale", before == .85 && reset.Scale == .85);

        var area = new WorldFluidityBudget();
        var ratio = area.Ratio(1200, 720, 2);
        check("Standard limits pixel area at high DPR and preserves the viewport aspect ratio",
            Math.Abs(1200 * 720 * ratio * ratio - 1280 * 720) < 1 && area.Ratio(480, 270, 2) == 2 && area.Ratio(1280, 720, 1) == 1);

        StandardChecks(check);
        PacingChecks(check);
    }

    // Feeds count frames of the same interval, advancing a shared clock.
    private static Action<double, int, double> Frames(Func<double, double, double, bool> sample)
    {
        var now = 0.0;
        return (interval, count, submit) =>
        {
            for (var i = 0; i < count; i++)
            {
                now += interval;
                sample(now, interval, submit);
            }
        };
    }
}
