using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The object in the player's hands, lifted or held on the ground, independent of any renderer. A view shows its copy.
/// </summary>
internal sealed class PlayerHeld<TSet> where TSet : WorldScatterSet
{
    private PlayerHeld(WorldCarryItem<TSet> item, PlayerDrag? drag, Vector3? contact)
    {
        (Item, Drag, Contact) = (item, drag, contact);
        Carry = new(item.HalfX, item.HalfZ, item.Height, item.Bottom);
    }

    internal WorldCarryItem<TSet> Item { get; }
    internal PlayerCarry Carry { get; }

    /// <summary>The state of an object pushed or pulled on the ground, or null when it is lifted.</summary>
    internal PlayerDrag? Drag { get; }

    /// <summary>The point of a dragged object the player chose, in engine space, or null when none was chosen.</summary>
    internal Vector3? Contact { get; }

    /// <summary>The hands have the object: a drag at once, a lift when the arms reach it.</summary>
    internal bool Attached => Drag is not null || Carry.Attached;

    /// <summary>The copy that blocks nobody because the hands have it, or null while the arms still reach.</summary>
    internal WorldCarryItem<TSet>? Loose => Attached ? Item : null;

    /// <summary>The copy left the garden, so the hands have nothing to hold.</summary>
    internal bool Gone => !Item.Set.IsShown(Item.Index);

    /// <summary>The pose the arms follow: the grip of a drag, or the reach and lift of a carried object.</summary>
    internal double[] Pose => Drag?.Pose ?? Carry.Pose;

    /// <summary>Advances a lift. True while its arms still move, when the hands have to be closed again; never for a drag.</summary>
    internal bool Advance(WorldCarry lift, double delta) => Drag is null && Carry.Advance(lift, delta);

    /// <summary>A lifted object leaves its place once the hands have it: where it stood, in that frame only.</summary>
    internal WorldCarryOrigin? TakeWhenReady(WorldRootHollows hollows, double nowMs) =>
        Drag is null ? Carry.TakeWhenReady(Item, hollows, nowMs) : null;

    /// <summary>What the hands hold after a grab, or null when the player could not take the object.</summary>
    internal static PlayerHeld<TSet>? Of(PlayerGrab result, WorldCarryItem<TSet> item, Vector3? contact) => result switch
    {
        PlayerGrab.Lifted => new(item, null, null),
        PlayerGrab.Dragged => new(item, item.BeginDrag(), contact),
        _ => null
    };

    /// <summary>Whether the hands have this copy.</summary>
    internal bool Has(WorldScatterSet set, int index) => Attached && ReferenceEquals(Item.Set, set) && Item.Index == index;
}
