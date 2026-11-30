namespace Ultima.Terrain;

/// <summary>
/// Fallback poses tried, in order, when a limb overlaps another character. The renderer applies
/// each attempt to the scene graph and tests it against the hitboxes, because only the posed
/// meshes give the limb volumes. Arm limbs are 1 (left) and 2 (right). Angles are radians.
/// </summary>
internal static class PlayerLimbRetraction
{
    // Shoulder reach kept and elbow flexion for one arm: pull the arm in, then fold it.
    private static ReadOnlySpan<double> ArmSteps => [1, -.9, .5, -.55, 0, -.25, 0, 0];

    // Elbow flexion tried when two extended arms must yield in the same frame.
    private static ReadOnlySpan<double> PairFlex => [-.25, 0];

    // Share of the forward stride kept by a shortened step.
    private static ReadOnlySpan<double> StepScales => [.65, .35, 0];

    internal const int ArmAttemptSize = 3;
    internal static int ArmAttempts => ArmSteps.Length / 2;
    internal static int PairAttempts => PairFlex.Length;
    internal static int StepAttempts => StepScales.Length;

    /// <summary>Shoulder roll of a relaxed arm hanging at the side.</summary>
    internal static double NeutralRoll(int limb) => limb == 1 ? -.055 : .055;

    /// <summary>
    /// Writes shoulder pitch, shoulder roll and elbow flexion for one attempt to free a single arm,
    /// starting from its current shoulder pitch and roll.
    /// </summary>
    internal static void Arm(int attempt, int limb, double pitch, double roll, Span<double> output)
    {
        var reach = ArmSteps[attempt * 2];
        var neutral = NeutralRoll(limb);
        output[0] = pitch * reach;
        output[1] = neutral + (roll - neutral) * reach;
        output[2] = ArmSteps[attempt * 2 + 1];
    }

    /// <summary>Writes shoulder pitch, shoulder roll and elbow flexion for both arms yielding together.</summary>
    internal static void Pair(int attempt, int limb, Span<double> output)
    {
        output[0] = 0;
        output[1] = NeutralRoll(limb);
        output[2] = PairFlex[attempt];
    }

    /// <summary>Only a lifted foot travelling forward or back can shorten its step.</summary>
    internal static bool CanShorten(double forward, double lift) => lift >= .02 && Math.Abs(forward) >= .04;

    internal static double StepScale(int attempt) => StepScales[attempt];

    /// <summary>
    /// World position of the sole centre for a shortened step. <paramref name="side"/> is -1 for the
    /// left leg and 1 for the right; <paramref name="footYaw"/> is the sole yaw relative to the body.
    /// </summary>
    internal static (double X, double Z) SoleCentre(double x, double z, double facing, int side, double spacing,
        double lateral, double forward, double shoeOffset, double footYaw)
    {
        var (sin, cos) = Math.SinCos(facing);
        var (footSin, footCos) = Math.SinCos(facing + footYaw);
        var offset = side * spacing + lateral;
        return (x + offset * cos + forward * sin + shoeOffset * footSin,
            z - offset * sin + forward * cos + shoeOffset * footCos);
    }
}
