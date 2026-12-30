using System.Numerics;

namespace Ultima.Terrain;

/// <summary>The shape of painted water, whatever draws it: a flat disc whose ripples keep their world direction.</summary>
internal static class WorldWaterShape
{
    /// <summary>Points around the rim of the disc.</summary>
    internal const int Sides = 24;

    /// <summary>Side of the square ripple image, in pixels.</summary>
    internal const int RippleSize = 128;

    /// <summary>Where the ripple image is read at the centre of the disc.</summary>
    internal static Vector2 CentreRipple { get; } = new(.5f, .5f);

    /// <summary>Where a point of the rim is, from the centre of the disc, and where the ripple image is read there.</summary>
    internal static (Vector3 Place, Vector2 Ripple) RimPoint(int index, float radius)
    {
        var (sin, cos) = MathF.SinCos(MathF.Tau * index / Sides);
        // U follows east and V north, so the ripples keep their world direction on every brush.
        return (new(cos * radius, 0, sin * radius), new(.5f + cos / 2, .5f - sin / 2));
    }
}
