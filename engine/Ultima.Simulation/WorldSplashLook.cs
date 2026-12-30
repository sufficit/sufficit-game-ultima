using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// How a drop breaking on a plant looks, whatever draws it: two thin lines opening from the leaf in a V. Places are for a
/// splash of size 1, in the axes of the scattered copies (Z mirrored).
/// </summary>
internal static class WorldSplashLook
{
    /// <summary>Where the two lines end, from the point the drop hit.</summary>
    internal static Vector3 Right { get; } = new(1, .8f, -.45f);

    /// <inheritdoc cref="Right"/>
    internal static Vector3 Left { get; } = new(-1, .8f, -.45f);

    /// <summary>The colour and opacity of the lines, which no light changes.</summary>
    internal static Vector4 Colour { get; } = new(.68f, .86f, 1, .68f);

    /// <summary>Whether drops break on the part of a plant made of this material: only its leaves, never bark or flowers.</summary>
    internal static bool Breaks(string? material) => material is "foliage" or "Leaves" or "bilberry_lod1";
}
