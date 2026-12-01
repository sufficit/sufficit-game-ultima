using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly double[] SkinLegResults = new double[2 * PlayerSkinLegs.LegOutputSize + 1];
    private static readonly PlayerSkinHeight SkinHeight = new();
    private static readonly PlayerArmSwing LeftArmSwing = new();
    private static readonly PlayerArmSwing RightArmSwing = new();

    [JSExport]
    internal static void UseNaturalGait() => _movement.NaturalGait = true;

    [JSExport]
    internal static double[] SolvePlayerSkinLegs(double[] legs, double root, double support, double weight, double delta)
    {
        var right = legs.AsSpan(PlayerSkinLegs.LegInputSize);
        var maximumShift = Math.Min(PlayerSkinLegs.HighestReachableHipShift(legs), PlayerSkinLegs.HighestReachableHipShift(right));
        // Only the natural gait of the dressed avatar vaults; the marker gait keeps the level path.
        var vault = _movement.NaturalGait
            ? PlayerSkinHeight.VaultWeight(_movement.Speed, _movement.WalkingSpeed, _movement.RunningSpeed) : 0;
        var drop = PlayerSkinHeight.VaultDrop(PlayerSkinLegs.TargetSpread(legs), PlayerSkinLegs.Length(legs));
        // The running flight lifts the feet and the hips together (PlayerFootContacts.Flight).
        var shift = (float)(SkinHeight.Advance(root, support, weight, maximumShift, delta, vault, drop) + PlayerFeet.Flight);
        PlayerSkinLegs.Solve(legs, SkinLegResults, shift);
        PlayerSkinLegs.Solve(right, SkinLegResults.AsSpan(PlayerSkinLegs.LegOutputSize), shift);
        SkinLegResults[^1] = shift;
        return SkinLegResults;
    }
}
