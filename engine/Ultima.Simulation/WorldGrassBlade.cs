using System.Numerics;

namespace Ultima.Terrain;

/// <summary>How a blade of grass looks and gives way to the wind and to a shoe, for every view alike.</summary>
internal static class WorldGrassBlade
{
    /// <summary>Share of a shoe's press that the grass follows.</summary>
    internal const float PressResponse = .88f;

    /// <summary>How rough grass is near the player and far away, from 0 (mirror) to 1.</summary>
    internal const float NearRoughness = .85f, FarRoughness = 1;

    /// <summary>The tint over the colour of the blades, the same near and far.</summary>
    internal static Vector3 Tint { get; } = new(.86f, .93f, .82f);

    /// <summary>The light a blade gives on its own, so grass in the shade is not black.</summary>
    internal static Vector3 Glow { get; } = new(.06f, .10f, .03f);

    /// <summary>How rough the planted lawn is, from 0 (mirror) to 1.</summary>
    internal const float LawnRoughness = .82f;

    /// <summary>The tint over the colour of the planted lawn.</summary>
    internal static Vector3 LawnTint { get; } = new(.82f, .92f, .72f);

    /// <summary>The light the planted lawn gives on its own, so it is not black in the shade.</summary>
    internal static Vector3 LawnGlow { get; } = new(.05f, .08f, .025f);

    /// <summary>
    /// Share of the wind a point of the blade follows, from its height above the root in metres: none at the root,
    /// growing with the square of the height, all of it from 10 cm up.
    /// </summary>
    internal static float Sway(float rise)
    {
        var height = Math.Clamp(rise * 10, 0, 1);
        return height * height;
    }

    /// <summary>Metres the tip of a blade leans for each metre per second of wind.</summary>
    internal const float TipBend = .0072f;

    /// <summary>How far the wind moves the tip of a blade, in metres: along the ground only, never up or down.</summary>
    internal static Vector3 Lean(Vector3 wind) => new Vector3(wind.X, 0, wind.Z) * TipBend;
}
