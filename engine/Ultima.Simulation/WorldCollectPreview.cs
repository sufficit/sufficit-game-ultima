namespace Ultima.Terrain;

/// <summary>
/// What the pointer marks before a collection, in engine space: the object itself, drawn <see cref="Scale"/> times
/// its size, or a ring of <see cref="Radius"/> metres on the soil. It uses no renderer type.
/// </summary>
internal readonly record struct WorldCollectPreview(bool Ring, double X, double Y, double Z, double Scale, double Radius)
{
    /// <summary>The mark for a click at a point, or null when that click would be refused.</summary>
    internal static WorldCollectPreview? Of(WorldCollectPick pick, PlayerSimulation body, WorldGround ground,
        double x, double y, double z, IReadOnlySet<string> collected)
    {
        if (!PlayerSession.Collectable(body, ground, x, y, z, pick.IsCollected(collected))) return null;
        return pick.Id is null
            ? new WorldCollectPreview(true, x, y + PlayerSession.MarkLift, z, 1, WorldCollected.SoilRadius)
            : new WorldCollectPreview(false, x, y, z, PlayerSession.MarkScale, 0);
    }
}
