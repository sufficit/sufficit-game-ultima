using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] ArmAttemptResult = new double[PlayerLimbRetraction.ArmAttemptSize];
    private static readonly double[] StepAttemptResult = new double[5];
    private static readonly double[] NoAttempt = [];

    /// <summary>
    /// One attempt to free an arm (limb 1 or 2) from its shoulder pitch and roll:
    /// [shoulder pitch, shoulder roll, elbow flexion], or an empty array after the last attempt.
    /// </summary>
    [JSExport]
    internal static double[] RetractArmAttempt(int attempt, int limb, double pitch, double roll)
    {
        if (attempt >= PlayerLimbRetraction.ArmAttempts) return NoAttempt;
        PlayerLimbRetraction.Arm(attempt, limb, pitch, roll, ArmAttemptResult);
        return ArmAttemptResult;
    }

    /// <summary>
    /// One attempt for two arms that yield together, in the same layout as
    /// <see cref="RetractArmAttempt"/>, or an empty array after the last attempt.
    /// </summary>
    [JSExport]
    internal static double[] RetractArmPairAttempt(int attempt, int limb)
    {
        if (attempt >= PlayerLimbRetraction.PairAttempts) return NoAttempt;
        PlayerLimbRetraction.Pair(attempt, limb, ArmAttemptResult);
        return ArmAttemptResult;
    }

    /// <summary>
    /// One shortened step for the player's leg (<paramref name="side"/> -1 left, 1 right) from its
    /// stride channels: [hip, knee, ankle, roll, shortening], or an empty array when the step cannot
    /// shorten or after the last attempt. The step surfaces must be current.
    /// </summary>
    [JSExport]
    internal static double[] ShortenedStepAttempt(int attempt, int side, double x, double y, double z, double facing,
        double forward, double lateral, double lift, double pitch, double footYaw, bool tunnels)
    {
        if (attempt >= PlayerLimbRetraction.StepAttempts || !PlayerLimbRetraction.CanShorten(forward, lift))
            return NoAttempt;
        var shortened = forward * PlayerLimbRetraction.StepScale(attempt);
        var (soleX, soleZ) = PlayerLimbRetraction.SoleCentre(x, z, facing, side, _player.Body.LegSpacing, lateral, shortened,
            _player.Body.ShoeOffset, footYaw);
        var support = StepSurfaceAt(soleX, soleZ, _player.Floor(_world.Ground, soleX, soleZ, y, tunnels), double.NaN);
        var angles = SolveShortenedFoot(y, support, shortened, lateral, lift, pitch);
        angles.AsSpan().CopyTo(StepAttemptResult);
        StepAttemptResult[4] = Math.Abs(forward - shortened);
        return StepAttemptResult;
    }
}
