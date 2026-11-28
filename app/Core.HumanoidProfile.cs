namespace Ultima.Models.Core;

/// <summary>
/// Optional authoring values for one humanoid. The species supplies defaults and validates ranges.
/// The same height and mass can describe distinct skeletons and body shapes.
/// </summary>
/// <param name="Species">Stable catalog identifier for the species resolver.</param>
/// <param name="Height">Standing height in meters, measured from the sole.</param>
/// <param name="Mass">Body mass in kilograms for the player dynamics.</param>
/// <param name="Build">Baseline width multiplier for the body, including limb diameters.</param>
/// <param name="LegRatio">Hip height as a fraction of standing height.</param>
/// <param name="FaceWidth">Horizontal multiplier for the head and facial features.</param>
/// <param name="EarScale">Ear size multiplier. Zero omits the separate ear geometry.</param>
/// <param name="Skin">Skin color in normalized RGB channels.</param>
/// <param name="Eyes">Iris color in normalized RGB channels.</param>
/// <param name="Hair">Hair color in normalized RGB channels.</param>
/// <param name="FemurRatio">Fraction of the hip-to-ankle length assigned to the femur.</param>
/// <param name="ArmLengthRatio">Shoulder-to-wrist length as a fraction of standing height.</param>
/// <param name="UpperArmRatio">Fraction of the shoulder-to-wrist length assigned to the upper arm.</param>
/// <param name="ChestScale">Chest width multiplier applied after baseline build.</param>
/// <param name="WaistCircumference">Optional abdominal circumference in meters, independent of build.</param>
/// <param name="ThighScale">Thigh diameter multiplier applied after baseline build.</param>
/// <param name="CalfScale">Calf diameter multiplier applied after baseline build.</param>
/// <param name="UpperArmScale">Upper arm diameter multiplier applied after baseline build.</param>
/// <param name="ForearmScale">Forearm diameter multiplier applied after baseline build.</param>
/// <param name="ShoulderHeightRatio">Shoulder joint height as a fraction of standing height, independent of arm length.</param>
public sealed record HumanoidProfile(
    string Species = HomoSapiens.SpeciesId,
    double? Height = null,
    double? Mass = null,
    double? Build = null,
    double? LegRatio = null,
    double? FaceWidth = null,
    double? EarScale = null,
    BodyColor? Skin = null,
    BodyColor? Eyes = null,
    BodyColor? Hair = null,
    double? FemurRatio = null,
    double? ArmLengthRatio = null,
    double? UpperArmRatio = null,
    double? ChestScale = null,
    double? WaistCircumference = null,
    double? ThighScale = null,
    double? CalfScale = null,
    double? UpperArmScale = null,
    double? ForearmScale = null,
    double? ShoulderHeightRatio = null);
