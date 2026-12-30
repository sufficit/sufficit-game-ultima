using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The shape of the player's scarf, whatever draws it: a flattened roll around the neck and a short folded end. Metres,
/// in the avatar file's space (face toward +Z), with the body standing.
/// </summary>
internal static class WorldScarfShape
{
    /// <summary>The two measures of the roll before it is flattened: its ring and its thickness.</summary>
    internal const float Ring = .15f, Thickness = .062f;

    /// <summary>How the roll is flattened to follow the neck.</summary>
    internal static Vector3 Flattening { get; } = new(1, .72f, 1.12f);

    /// <summary>The centre of the roll.</summary>
    internal static Vector3 Collar { get; } = new(0, 1.418f, .012f);

    /// <summary>Where the loose end hangs from.</summary>
    internal static Vector3 Anchor { get; } = new(-.03f, 1.40f, -.088f);

    /// <summary>The size of the loose end: thick enough to read as cloth from the side rather than as a strap.</summary>
    internal static Vector3 End { get; } = new(.07f, .20f, .022f);

    /// <summary>The centre of the loose end, from the point it hangs from.</summary>
    internal static Vector3 EndCentre { get; } = new(0, -End.Y / 2, 0);
}
