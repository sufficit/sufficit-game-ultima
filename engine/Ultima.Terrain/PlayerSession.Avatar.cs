using Ultima.Models.Core;

namespace Ultima.Terrain;

// The dressed avatar of one player: gait, legs, cloth, authored poses and actions. Each returned array belongs to
// this session and is written again by the next call.
internal sealed partial class PlayerSession
{
    private readonly double[] _skinLegs = new double[2 * PlayerSkinLegs.LegOutputSize + 1];
    private readonly double[] _skinPlacement = new double[PlayerSkinPlacement.OutputSize];
    private readonly double[] _cloth = new double[PlayerOutfit.MotionChannels];

    internal void UseNaturalGait() => Movement.NaturalGait = true;

    /// <summary>Solves both legs of the avatar; the last value is the hip shift. See <see cref="PlayerSkinLegs"/>.</summary>
    internal double[] SolveSkinLegs(double[] legs, double root, double support, double weight, double delta)
    {
        var right = legs.AsSpan(PlayerSkinLegs.LegInputSize);
        var maximumShift = Math.Min(PlayerSkinLegs.HighestReachableHipShift(legs), PlayerSkinLegs.HighestReachableHipShift(right));
        // Only the natural gait of the dressed avatar vaults; the marker gait keeps the level path.
        var vault = Movement.NaturalGait
            ? PlayerSkinHeight.VaultWeight(Movement.Speed, Movement.WalkingSpeed, Movement.RunningSpeed) : 0;
        var drop = PlayerSkinHeight.VaultDrop(PlayerSkinLegs.TargetSpread(legs), PlayerSkinLegs.Length(legs));
        // The running flight lifts the feet and the hips together (PlayerFootContacts.Flight).
        var shift = (float)(SkinHeight.Advance(root, support, weight, maximumShift, delta, vault, drop) + Feet.Flight);
        PlayerSkinLegs.Solve(legs, _skinLegs, shift);
        PlayerSkinLegs.Solve(right, _skinLegs.AsSpan(PlayerSkinLegs.LegOutputSize), shift);
        _skinLegs[^1] = shift;
        return _skinLegs;
    }

    /// <summary>Avatar placement and garment morph weights for a frame; see <see cref="PlayerSkinPlacement"/>.</summary>
    internal double[] PlaceSkin(double[] posture, double support, double rootY, double floorOffset, double scaleY,
        double height, double[] authored, double[] cloth)
    {
        PlayerSkinPlacement.Apply(posture, support, rootY, floorOffset, scaleY, height, authored, cloth, _skinPlacement);
        // Airborne poses keep the skinned ankles following the continuous driver targets.
        if (Posture.Airborne && posture[2] < PlayerSkinPlacement.FootThreshold && posture[3] < PlayerSkinPlacement.FootThreshold)
            _skinPlacement[3] = 1;
        if (Drag.Active)
        {
            // Brace over the planted feet before the leg and palm solvers run.
            _skinPlacement[1] -= height * .07;
            _skinPlacement[2] += height * .105;
        }
        return _skinPlacement;
    }

    internal double[] AdvanceOutfit(double vx, double vz, double wind, double yaw, double phase, double delta, double windBearing)
    {
        Outfit.AdvanceFabric(vx, vz, wind, yaw, phase, delta, _cloth, Posture.VerticalSpeed, Posture.Airborne, windBearing);
        return _cloth;
    }

    /// <summary>The frame of <see cref="PlayerAuthoredLayers"/>; actionProgress is 0 to 1, or -1 without an action.</summary>
    internal double[] AdvanceAuthoredPose(double delta, double actionProgress) =>
        AuthoredLayers.Advance(delta, actionProgress, Posture, Movement.Speed);

    /// <summary>Starts an action, null when unknown. The dressed avatar also selects its authored pose.</summary>
    internal ActionClip? BeginAction(string name, ActionClip? model, bool dressed) =>
        PlayerActions.Resolve(name, model, dressed ? AuthoredLayers.BeginAction(name, Movement.NaturalGait) : 0);
}
