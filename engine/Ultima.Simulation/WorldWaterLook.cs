using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// How painted water looks in every view: its linear colour, the faint light it gives off so it never turns black, how
/// much of it is seen over the ground below and how rough its surface is.
/// </summary>
internal readonly record struct WorldWaterLook(Vector3 Colour, Vector3 Glow, float Opacity, float Roughness)
{
    /// <summary>The look of the map's painted water.</summary>
    internal static WorldWaterLook Painted { get; } = new(new(.10f, .34f, .55f), new(.02f, .05f, .08f), .74f, .12f);
}
