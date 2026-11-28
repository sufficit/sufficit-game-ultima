namespace Ultima.Models.Core;

/// <summary>
/// Resolved, symmetric body measurements shared by model generation, the rig,
/// movement and camera. Lengths are in meters. Vertical joint positions are
/// measured from the soles in the neutral pose.
/// </summary>
public sealed record HumanoidBody(
    string Species, double Height, double Mass, double Build, double LegRatio,
    double FaceWidth, double EarScale, BodyColor Skin, BodyColor Eyes, BodyColor Hair,
    double FemurRatio, double ArmLengthRatio, double UpperArmRatio, double ChestScale,
    double? WaistCircumference, double ThighScale, double CalfScale, double UpperArmScale, double ForearmScale,
    double ShoulderHeightRatio = HumanoidBody.DefaultShoulderHeightRatio)
{
    /// <summary>Offsets the ankle pivot from the center of the sole geometry.</summary>
    public const double SoleClearance = .004;
    public double EyeHeight => Height * .937;
    public double CameraTargetHeight => Height * (1.30 / 1.75);
    public double FloorOffset => .03;
    public double HipHeight => Height * LegRatio;
    // The baseline leg radius sets shoe and ankle dimensions even when individual leg widths change.
    public double LegRadius => Height * .039 * Build;
    public double ThighRadius => LegRadius * ThighScale;
    public double CalfRadius => LegRadius * CalfScale;
    public double AnkleHeight => LegRadius * 1.25 * .55;
    public double AnkleJoint => AnkleHeight - SoleClearance;
    public double LegLength => HipHeight - AnkleJoint;
    public double FemurLength => LegLength * FemurRatio;
    // The two segments always add up to the same hip-to-ankle span.
    public double TibiaLength => LegLength - FemurLength;
    public double KneeHeight => HipHeight - FemurLength;
    public double LegSpacing => Height * .052 * Build;
    public double ShoeOffset => .9 * LegRadius;
    public double TorsoRadius => Height * .088 * Build * ChestScale;
    // The current model uses a circular cross-section at the widest part of the abdomen.
    public double WaistRadius => WaistCircumference is { } waist ? waist / Math.Tau : TorsoRadius;
    public double ArmRadius => Height * .026 * Build;
    public double UpperArmRadius => ArmRadius * UpperArmScale;
    public double ForearmRadius => ArmRadius * ForearmScale;
    // MPFB2 CC0 base mesh joint helpers at d9648f3257a0b9712281d466245f30d656250154.
    // Use each helper's vertex centroid, the body-only Y bounds and the sole-to-crown span.
    // Y ratios are heights above the soles. X ratios are absolute offsets from the centerline.
    // These coefficients describe one model and pose. Anny's bundled mesh has the same helpers.
    // Source and comparison method are recorded in docs/activities/202611270952-humanoid-shoulder-references.md.
    public const double DefaultShoulderHeightRatio = .80518;
    public const double ClavicleHeightRatio = .80191;
    public const double ClavicleOffsetRatio = .01594;
    public const double ShoulderOffsetRatio = .10067;
    // Scale the reference pivot's lateral placement with stature, build and chest breadth.
    public double ArmOffset => Height * ShoulderOffsetRatio * Build * ChestScale;

    // ANSUR II external landmarks from one row near the sample medians at 1.75 m of stature.
    // Acromion 1.435 m above the soles, axilla 1.324 m, bideltoid breadth 0.492 m.
    // In the 1.74–1.76 m military cohort, acromion P5–P95 is 1.409–1.463 m for men
    // (n=485) and 1.419–1.467 m for women (n=56). These are sample bands for the surface.
    // The sleeve heights preserve the measured exterior offsets from the reference pivot,
    // scaled by stature. The width can expand to enclose a thicker upper arm.
    // https://www.openlab.psu.edu/ansur2/
    public double ShoulderSurfaceHeight => ShoulderHeight + Height * (1.435 / 1.75 - DefaultShoulderHeightRatio);
    public double AxillaHeight => ShoulderHeight + Height * (1.324 / 1.75 - DefaultShoulderHeightRatio);
    /// <summary>Distance in meters from the centerline to the outside edge of one sleeve.</summary>
    public double ShoulderOuterEdge => Math.Max(Height * (.246 / 1.75) * Build * ChestScale, ArmOffset + UpperArmRadius);
    /// <summary>Height of the shoulder pivot above the sole in meters.</summary>
    public double ShoulderHeight => Height * ShoulderHeightRatio;
    public double ElbowHeight => ShoulderHeight - Height * ArmLengthRatio * UpperArmRatio;
    public double WristHeight => ShoulderHeight - Height * ArmLengthRatio;
    /// <summary>
    /// Horizontal movement envelope. Regional geometry can expand the baseline
    /// radius to account for wider arms, chest, abdomen, or legs.
    /// </summary>
    public double ColliderRadius
    {
        get
        {
            var armGrowth = (TorsoRadius - Height * .088 * Build) +
                (Math.Max(UpperArmRadius, ForearmRadius) - ArmRadius) * 2.3;
            var radius = .25 * (Height / 1.75) * Build + Math.Max(0, armGrowth);
            return Math.Max(Math.Max(radius, ShoulderOuterEdge),
                Math.Max(WaistRadius, LegSpacing + Math.Max(ThighRadius, CalfRadius)));
        }
    }
}
