using static BrowserTest;

internal static partial class SkinTerrain
{
    private const int X = 0, Y = 1, Z = 2, Yaw = 3, Weight = 4, Cpu = 5, Frame = 6;
    private const int FirstFoot = 7, FootSize = 6;
    private const int Lift = 3, HillGap = 4, StepGap = 5;

    private static void Verify(double[][] rows, string? build, bool custom, bool skin)
    {
        Check(rows.All(row => row.Length == 19 && row.All(double.IsFinite)) && rows.Length > 40,
            "The terrain route collected complete poses.", rows.Length);
        var hill = rows.Where(row => row[Z] is > .5 and < 2.8 && row[Weight] > .65).ToArray();
        var step = rows.Where(row => row[Z] is > 3 and < 4.25 && row[Weight] > .65).ToArray();
        var motion = rows.Where(row => row[Weight] > .65 && Math.Abs(row[X]) < .05).ToArray();
        var footOffsets = new[] { FirstFoot, FirstFoot + FootSize };
        var hillDrift = footOffsets.Select(offset => PlantedDrift(hill, offset)).ToArray();
        var stepDrift = footOffsets.Select(offset => PlantedDrift(step, offset)).ToArray();
        var walkCost = motion.Select(row => row[Cpu]).ToArray();
        var drawn = motion.Select(row => row[Frame]).Where(value => value > 0).ToArray();
        var support = step.Count(row => footOffsets.Any(offset =>
            row[offset + Z] is > 3.46 and < 3.93 && row[offset + Lift] < .002));
        var swingGaps = step.SelectMany(row => footOffsets
            .Where(offset => row[offset + Lift] > .025 && row[offset + StepGap] < 1e3)
            .Select(offset => row[offset + StepGap])).ToArray();
        var hillGap = hill.Min(row => footOffsets.Min(offset => row[offset + HillGap]));
        var stepGap = step.Min(row => footOffsets.Min(offset => row[offset + StepGap]));
        var restGap = rows.TakeWhile(row => row[Weight] < .04).Min(row => footOffsets.Min(offset => row[offset + HillGap]));
        var ascent = rows.Where(row => row[Z] is > .6 and < 2.7).Max(row => row[Y]) - rows[0][Y];
        var stopped = rows[^1];
        var turn = Math.Abs(Math.IEEERemainder(stopped[Yaw] - rows[0][Yaw], Math.Tau));
        var evidence = new { build, mode = Mode, skin, custom, samples = rows.Length, support, ascent, turn,
            hillDrift, stepDrift, restGap, hillGap, stepGap, swingSamples = swingGaps.Length,
            swingGap = swingGaps.Length == 0 ? (double?)null : swingGaps.Min(),
            cpuMs = new { p50 = Percentile(walkCost, .5), p95 = Percentile(walkCost, .95) },
            drawIntervalMs = new { p50 = Percentile(drawn, .5), p95 = Percentile(drawn, .95) } };
        Log(evidence);
        Check(hill.Length > 10 && step.Length > 10 && ascent > .18 && (!skin || support >= 2) && swingGaps.Length >= 2,
            "Both surfaces were traversed with swing and stance samples over the step.", evidence);
        Check(hillDrift.Concat(stepDrift).All(value => value < .025) && hillGap > -.035 && stepGap > -.026 && swingGaps.Min() > -.01,
            "Planted feet stay anchored and swinging soles clear the step.", evidence);
        Check(turn > 2.8 && Math.Abs(stopped[Z] - rows[^4][Z]) <= .005,
            "The avatar reverses and stops.", evidence);
    }

    // Measure each support episode separately. A new step is allowed to choose
    // a new world-space anchor after the previous contact ends.
    private static double PlantedDrift(double[][] frames, int foot)
    {
        var max = 0d;
        double[]? start = null;
        double[]? previous = null;
        foreach (var row in frames)
        {
            if (previous is not null && (Math.Abs(row[Z] - previous[Z]) > .13 ||
                Math.Abs(Math.IEEERemainder(row[Yaw] - previous[Yaw], Math.Tau)) > .1))
                start = null;
            previous = row;
            if (row[foot + Lift] > .002) { start = null; continue; }
            start ??= row;
            max = Math.Max(max, double.Hypot(row[foot + X] - start[foot + X], row[foot + Z] - start[foot + Z]));
        }
        return max;
    }

    private static double Percentile(double[] values, double percentile)
    {
        if (values.Length == 0) return 0;
        Array.Sort(values);
        return values[(int)Math.Floor((values.Length - 1) * percentile)];
    }
}
