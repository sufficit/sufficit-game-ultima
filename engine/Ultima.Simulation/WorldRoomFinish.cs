namespace Ultima.Terrain;

/// <summary>
/// How the surface of a room's box looks, from the finish its author named: how much of it is seen, how rough it is,
/// how strongly it glows in its own colour and whether a picture covers it.
/// </summary>
internal readonly record struct WorldRoomFinish(float Opacity, float Roughness, float Glow, bool Pictured)
{
    /// <summary>Whether what stands behind the surface shows through it.</summary>
    internal bool SeeThrough => Opacity < 1;

    /// <summary>The look of a finish; an unknown or missing one is plain and matte.</summary>
    internal static WorldRoomFinish Of(string? finish) => finish switch
    {
        "glass" => new(.25f, .12f, 0, false),
        "light" => new(1, .76f, .8f, false),
        "screen" => new(1, .76f, .45f, false),
        "wood" or "carpet" or "stone" => new(1, .76f, 0, true),
        _ => new(1, .76f, 0, false),
    };
}
