namespace Ultima.Terrain;

/// <summary>What a crowd walker shows at each distance and which limb of <see cref="WorldCrowdWalk"/> carries each part.</summary>
internal static class WorldCrowdBody
{
    /// <summary>Metres from which a walker is drawn coarse, and beyond which it is not drawn.</summary>
    internal const float CoarseFrom = 24, DrawDistance = 75;

    /// <summary>How rough a walker's surface is, from 0 (mirror) to 1.</summary>
    internal const float Roughness = .9f;

    /// <summary>Whether a part of the body still shows on a coarse walker: eyes and hands are too small.</summary>
    internal static bool ShowsCoarse(string group) =>
        group != "eyes" && !group.StartsWith("hand-", StringComparison.Ordinal);

    /// <summary>The limb a point of a part follows: 0 trunk, 1 left leg, 2 right leg, 3 left arm or 4 right arm.</summary>
    internal static int Limb(string group, float x) => group switch
    {
        "legs" or "shoes" => x < 0 ? 1 : 2,
        "arm-left" or "hand-left" => 3,
        "arm-right" or "hand-right" => 4,
        _ => 0,
    };
}
