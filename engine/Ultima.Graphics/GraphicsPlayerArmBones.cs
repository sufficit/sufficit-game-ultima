using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>
/// The drawn body's bones that hold, push and pull objects, found once: a search by name walks the whole skeleton and
/// carrying or dragging asks for them several times a frame. A bone the avatar lacks is null and the rig's own is used.
/// </summary>
internal sealed class GraphicsPlayerArmBones(Node visual)
{
    private readonly Node?[] _upper = [visual.Find("upperarm_l"), visual.Find("upperarm_r")];
    private readonly Node?[] _fore = [visual.Find("lowerarm_l"), visual.Find("lowerarm_r")];
    private readonly Node?[] _hand = [visual.Find("hand_l"), visual.Find("hand_r")];
    private readonly Node?[] _knuckle = [visual.Find("middle_01_l"), visual.Find("middle_01_r")];

    internal Node? Spine { get; } = visual.Find("spine_01");

    internal Node? UpperArm(int side) => _upper[side];

    internal Node? Forearm(int side) => _fore[side];

    /// <summary>Between the wrist and the middle knuckle.</summary>
    internal Vector3? Palm(int side) => _hand[side] is { } hand && _knuckle[side] is { } knuckle
        ? (hand.WorldMatrix.Translation + knuckle.WorldMatrix.Translation) / 2
        : null;
}
