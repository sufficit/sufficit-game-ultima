namespace Ultima.Terrain;

/// <summary>
/// The measurements, in metres, of a character without an anatomy packet: where its joints rest and how long and
/// thick its limbs are. A robed character has no articulated legs or arms.
/// </summary>
internal static class WorldCastFrame
{
    internal const double Height = 1.75, HipHeight = Height * .44, LegRadius = Height * .039;
    internal const double AnkleHeight = LegRadius * 1.25 * .55, LegSegment = (HipHeight - AnkleHeight + .004) / 2;
    internal const double LegSpacing = Height * .052, ShoeOffset = .9 * LegRadius, ArmOffset = Height * .10067;
    internal const double UpperArm = Height * .17, Forearm = Height * .18, ArmRadius = Height * .026;

    private const double ShoulderRatio = .80518, RobeHeight = 1.7;

    /// <summary>Heights of the arm joints above the ground.</summary>
    internal const double ShoulderHeight = Height * ShoulderRatio, ElbowHeight = Height * (ShoulderRatio - .17), WristHeight = Height * (ShoulderRatio - .35);

    /// <summary>Half the height of the head.</summary>
    internal static float Head(bool robed) => (float)(robed ? RobeHeight * .075 : Height * .07);

    /// <summary>Height of the base of the head, where it turns.</summary>
    internal static float HeadBase(bool robed) => (float)(robed ? RobeHeight * .82 : Height - 2 * Head(false));

    /// <summary>Height of the joint that bends the upper body.</summary>
    internal static double Waist(bool robed) => robed ? RobeHeight * .52 : HipHeight;
}
