using System.Numerics;

namespace Ultima.Terrain;

// Taking one garden object: lifted when the arms can, dragged when it is loose, solid and within reach.
internal sealed partial class PlayerSession
{
    /// <summary>
    /// Lifts or grips an object at a point (renderer axes, Z mirrored). The player's place and yaw are in engine axes.
    /// A plant already out of the ground is taken like any loose object; a rooted one is never dragged.
    /// </summary>
    internal PlayerGrab Grab<TSet>(WorldCarryItem<TSet> item, Vector3 point, double x, double z, double yaw) where TSet : WorldScatterSet
    {
        var loose = item.Set.IsMoved(item.Index);
        if (BeginLift(item.Kind, loose, item.Mass, item.Reach, item.HalfX, item.HalfZ, item.Height) >= 0) return PlayerGrab.Lifted;
        if (!loose && item.Kind != 1 || item.Set.Shape is null) return PlayerGrab.TooHeavy;
        if (!WorldDrag.CanReachContact(x - point.X, z + point.Z)) return PlayerGrab.OutOfReach;
        var place = item.Set.Translation(item.Index);
        return BeginDrag(item.Mass, place.X, -place.Z, item.Yaw, x, z, yaw, point.X, -point.Z)
            ? PlayerGrab.Dragged : PlayerGrab.TooHeavy;
    }

    /// <summary>Moves the grip towards a point on the dragged object (renderer axes, Z mirrored).</summary>
    internal void AimGrip<TSet>(PlayerDrag drag, WorldCarryItem<TSet> item, Vector3 point) where TSet : WorldScatterSet
    {
        var place = item.Set.Translation(item.Index);
        Drag.Aim(point.X - place.X, place.Z - point.Z, drag.Yaw);
    }
}
