using Ultima.Terrain;

internal static partial class WorldFramePacingChecks
{
    private static void StandardChecks(Action<string, bool> check)
    {
        var budget = new WorldFluidityBudget();
        var frames = Frames(budget.Sample);
        frames(1000.0 / 60, 120, 4);
        frames(50, 1, 4);
        frames(1000.0 / 60, 60, 4);
        var spike = budget.Scale;
        budget.Reset();
        frames(1000.0 / 30, 56, 4);
        var slow = budget.Scale;
        frames(1000.0 / 30, 100, 4);
        var floor = budget.Scale;
        frames(1000.0 / 60, 150, 4);
        var waiting = budget.Scale;
        frames(1000.0 / 60, 1000, 4);
        check("Standard scales down after repeated misses and restores quality slowly",
            spike == 1 && slow == .70 && floor == .70 && waiting == .70 && budget.Scale == 1);

        var display = new WorldFluidityBudget();
        var refresh = Frames(display.Sample);
        refresh(1000.0 / 120, 23, 4);
        refresh(1000.0 / 60, 1, 4);
        refresh(1000.0 / 120, 23, 4);
        var stillSixty = display.TargetFps;
        refresh(1000.0 / 120, 1, 4);
        var ninety = display.TargetFps;
        refresh(1000.0 / 60, 70, 4);
        var lowered = display.Scale;
        display.Reset();
        check("Standard needs a sustained high refresh cadence before targeting 90 FPS",
            stillSixty == 60 && ninety == 90 && lowered == .85 && display.TargetFps == 60 && display.Scale == .85);

        var spikes = new WorldFluidityBudget();
        var spiky = Frames(spikes.Sample);
        for (var i = 0; i < 30; i++)
        {
            spiky(1000.0 / 60, 7, 4);
            spiky(21, 1, 4);
        }
        check("Standard preserves detail when recurring short spikes leave the average near 60 FPS", spikes.Scale == 1);
    }

    private static void PacingChecks(Action<string, bool> check)
    {
        var economy = new WorldFramePacing(true, false);
        var standard = new WorldFramePacing(false, true);
        var full = new WorldFramePacing(false, false);
        var terrain = WorldFramePacing.ForProfile("terreno");
        check("Light Terrain keeps the full viewport DPR while Standard adapts the whole scene",
            !terrain.UsesStandardBudget && terrain.Ratio(1200, 720, 2, false) == 2 &&
            terrain.ResolutionScale(false) == 1 && !terrain.AfterDraw(100, 50, 40, true, false) &&
            WorldFramePacing.ForProfile("padrao").UsesStandardBudget);
        check("Capped rendering waits for its draw interval while other profiles draw every frame",
            !economy.DrawDue(100, 80, true, false) && economy.DrawDue(100, 100 - 1000.0 / 30 + 1, true, false) &&
            !economy.DrawDue(100, 40, false, false) && economy.DrawDue(100, double.NegativeInfinity, false, false) &&
            !full.DrawDue(100, 90, true, true) && full.DrawDue(100, 100 - 1000.0 / 24 + 1, true, true) &&
            standard.DrawDue(100, 99, false, false));

        check("Capped rendering keeps 1280 × 720 at most and other profiles follow the DPR",
            economy.Ratio(2560, 1440, 2, false) == .5 && economy.Ratio(0, 0, 0, false) == 1 &&
            full.Ratio(800, 600, 3, false) == 3 && full.Ratio(800, 600, .1, false) == .25 &&
            standard.Ratio(1280, 720, 2, false) == 1 && full.Ratio(800, 600, 2, true) == 1);

        check("Software rendering never adapts and reports no FPS target",
            !standard.AfterDraw(100, 50, 40, true, true) && double.IsNaN(standard.TargetFps(true)) &&
            standard.TargetFps(false) == 60 && double.IsNaN(economy.TargetFps(false)) && economy.ResolutionScale(true) == 1);

        standard.SetManualScale(70);
        check("Live resolution uses native DPR, pauses adaptation and respects the software ceiling",
            standard.Ratio(1200, 720, 2, false) == 1.4 &&
            !standard.AfterDraw(100, 50, 25, true, false) &&
            standard.Ratio(1200, 720, 2, true) == 1);
        standard.SetManualScale(0);
        check("Clearing live resolution restores the standard pixel budget",
            standard.Ratio(1280, 720, 2, false) == 1);
    }
}
