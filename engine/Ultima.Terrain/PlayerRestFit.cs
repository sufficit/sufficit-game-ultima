using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Fits the dressed skin to the supine pose on a level support. The Quaternius LayToIdle key
/// provided the layout; the directions fit the Innerscene proportions. Rest axes are +Y up,
/// +Z toward the feet and X across the shoulders, turned by the lying yaw.
/// Input: world positions (x, y, z) of <see cref="Joints"/>, then [total yaw (lying yaw plus actor
/// facing), weight, actor x, actor y, actor z, actor facing, support height, visual scale]. Output: a world-space rotation (x, y, z, w)
/// per segment, then the head roll and the two hand rolls, then the visual offset (x, y, z).
/// The renderer applies each rotation after the bone's current world rotation, in order.
/// </summary>
internal static partial class PlayerRestFit
{
    internal static readonly string[] Joints =
    [
        "pelvis", "spine_01", "spine_02", "spine_03", "neck_01", "head",
        "upperarm_l", "lowerarm_l", "hand_l", "middle_01_l", "index_01_l", "pinky_01_l",
        "upperarm_r", "lowerarm_r", "hand_r", "middle_01_r", "index_01_r", "pinky_01_r",
        "thigh_l", "calf_l", "foot_l", "ball_l", "thigh_r", "calf_r", "foot_r", "ball_r"
    ];

    // Nearest listed ancestor of each joint, or -1.
    private static readonly int[] Parents =
        [-1, 0, 1, 2, 3, 4, 3, 6, 7, 8, 8, 8, 3, 12, 13, 14, 14, 14, 0, 18, 19, 20, 0, 22, 23, 24];

    // (bone, child, target direction in rest axes), applied in order.
    private static readonly (int Node, int Child, Vector3 Direction)[] Segments =
    [
        (1, 2, new(0, .12f, -1)), (3, 4, new(0, .045f, -1)), (4, 5, new(-.05f, .16f, -1)),
        (6, 7, new(-.36f, -.195f, .91f)), (7, 8, new(-.18f, -.09f, .98f)), (8, 9, new(-.09f, -.055f, 1)),
        (12, 13, new(.32f, -.205f, .925f)), (13, 14, new(.15f, -.07f, .99f)), (14, 15, new(.14f, -.055f, 1)),
        (18, 19, new(-.09f, -.02f, .996f)), (19, 20, new(-.07f, -.03f, .997f)), (20, 21, new(-.32f, .72f, .62f)),
        (22, 23, new(.12f, .045f, .992f)), (23, 24, new(.04f, -.105f, .994f)), (24, 25, new(.38f, .65f, .658f))
    ];

    internal static int[] SegmentNodes { get; } = Segments.Select(segment => segment.Node).ToArray();
    internal const int InputExtras = 8;
    internal static int InputLength => Joints.Length * 3 + InputExtras;
    internal static int OutputLength => (Segments.Length + 3) * 4 + 3;
    // Head roll toward the shoulder in radians, and the pelvis rise in metres at reference scale,
    // calibrated against the back of the dressed mesh.
    private const double HeadRoll = .12, PelvisRise = .082;
}
