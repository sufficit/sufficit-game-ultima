namespace Ultima.Terrain;

/// <summary>How a blade of grass gives way to the wind and to a shoe, for every view alike.</summary>
internal static class WorldGrassBlade
{
    /// <summary>Share of a shoe's press that the grass follows.</summary>
    internal const float PressResponse = .88f;

    /// <summary>
    /// Share of the wind a point of the blade follows, from its height above the root in metres: none at the root,
    /// growing with the square of the height, all of it from 10 cm up.
    /// </summary>
    internal static float Sway(float rise)
    {
        var height = Math.Clamp(rise * 10, 0, 1);
        return height * height;
    }
}
