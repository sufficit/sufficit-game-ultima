namespace Ultima.Terrain;

internal sealed partial class PlayerAuthoredLayers
{
    // Where each weight sits in the frame's header.
    private const int BodyWeight = 0, LegWeight = 2, ArmWeight = 3;

    /// <summary>The leg joints, which take the clip only after the ground solve, hip to foot on each side.</summary>
    internal static string[] LegJoints { get; } = [.. PlayerAuthoredPoses.Joints.Where((_, joint) => IsLeg(joint))];

    /// <summary>Whether a joint, by its place in <see cref="PlayerAuthoredPoses.Joints"/>, belongs to a leg.</summary>
    internal static bool IsLeg(int joint) => joint is >= 8 and <= 10 or >= 15 and <= 17;

    /// <summary>Which value of the frame's header says how far this joint turns toward the clip.</summary>
    internal static int WeightOf(int joint) =>
        IsLeg(joint) ? LegWeight : joint is >= 4 and <= 7 or >= 11 and <= 14 ? ArmWeight : BodyWeight;
}
