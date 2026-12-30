using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Where a lifted copy stood before it left its place (renderer axes, as in the set), so an interrupted carry can
/// return it. <paramref name="Uprooted"/> tells that a rooted plant came out of the ground with this lift.
/// </summary>
internal sealed record WorldCarryOrigin(Vector3 Translation, Quaternion Rotation, bool Moved, bool Uprooted)
{
    internal static WorldCarryOrigin Of<TSet>(WorldCarryItem<TSet> item) where TSet : WorldScatterSet
    {
        var moved = item.Set.IsMoved(item.Index);
        return new(item.Set.Translation(item.Index), item.Set.Rotation(item.Index), moved, item.Root is not null && !moved);
    }

    /// <summary>Stands the copy where it was lifted, moved by a player only if it already was.</summary>
    internal void Return<TSet>(WorldCarryItem<TSet> item) where TSet : WorldScatterSet
        => item.Set.Place(item.Index, Translation, Rotation, Moved);
}
