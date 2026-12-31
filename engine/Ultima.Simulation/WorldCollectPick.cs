namespace Ultima.Terrain;

/// <summary>
/// What a collection at the pointer takes: a scattered copy, an object of the map, painted water, or the soil when
/// <see cref="Id"/> is null. The view only tells what its ray met; it uses no renderer type.
/// </summary>
internal readonly record struct WorldCollectPick(string? Id, string? Asset, WorldEditOp? Water)
{
    /// <summary>
    /// A copy of a scattered set comes first, then an object still on the map, then water. An index below zero or an
    /// object that left the map is not a resource, so what remains is the soil.
    /// </summary>
    internal static WorldCollectPick Of(WorldScatterSet? set, int index, string? uid, WorldPlacedObjects placed, WorldWater? water)
    {
        if (set is not null && index >= 0) return new(set.ResourceId(index), set.Asset, null);
        if (uid is not null && placed.Asset(uid) is { } asset) return new("placed:" + uid, asset, null);
        return water is null ? default : new(water.Id, "material.water", water.Op);
    }

    /// <summary>The action the body plays: soil is dug, everything else is gathered.</summary>
    internal string Action => Id is null ? "dig" : "gather";

    /// <summary>Whether the world already gave this resource. Soil is never used up here.</summary>
    internal bool IsCollected(IReadOnlySet<string> collected) => Id is not null && collected.Contains(Id);

    /// <summary>What the page is told when the action hits, at an engine-space point.</summary>
    internal string Target(WorldGround ground, double x, double y, double z) => Id is null || Asset is null
        ? WorldCollectTarget.Soil(ground.Palette.MaterialLabel(x, y, z), x, z)
        : WorldCollectTarget.Object(Id, Asset, x, z, Water is null ? null : (Water.X, Water.Z, Water.R));
}
