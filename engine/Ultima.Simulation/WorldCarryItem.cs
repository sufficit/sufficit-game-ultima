using System.Numerics;

namespace Ultima.Terrain;

/// <summary>One scattered copy a player can lift, with its measures.</summary>
internal sealed record WorldCarryItem<TSet>(TSet Set, int Index, int Kind, double HalfX, double HalfZ, double Height, double Bottom,
    double Reach, (double Radius, double Depth)? Root, double Mass) where TSet : WorldScatterSet
{
    internal string Id => Set.ResourceId(Index);

    /// <summary>A plant still in the ground: lifting it uproots it. Once moved it is a loose object.</summary>
    internal bool Rooted => Kind == 2 && !Set.IsMoved(Index);

    /// <summary>How far the copy is turned now, in engine axes.</summary>
    internal double Yaw => -2 * Math.Atan2(Set.Rotation(Index).Y, Set.Rotation(Index).W);

    /// <summary>Where the copy stands now, in engine axes: mirroring Z turns the other way around X and Y.</summary>
    internal WorldLoadPlace Place
    {
        get
        {
            var (at, turn) = (Set.Translation(Index), Set.Rotation(Index));
            return new(at with { Z = -at.Z }, new(-turn.X, -turn.Y, turn.Z, turn.W), Set.Scale(Index));
        }
    }

    /// <summary>
    /// The clod of earth an uprooted plant carries: its centre in engine axes, its half sizes and whether it shows.
    /// Null for a plant still in the ground and for an object without roots.
    /// </summary>
    internal (Vector3 Centre, Vector3 HalfSize, bool Shown)? Clod
    {
        get
        {
            if (Root is not { } root || !Set.IsMoved(Index)) return null;
            var at = Set.Translation(Index);
            return (new(at.X, at.Y + (float)WorldRootHollows.ClodHeight(Bottom, root.Depth), -at.Z),
                new((float)root.Radius, (float)root.Depth, (float)root.Radius), Set.IsShown(Index));
        }
    }

    /// <summary>The state of a drag that begins now. The engine's arm pose is shared, so each drag blends its own copy.</summary>
    internal PlayerDrag BeginDrag()
    {
        var drag = new PlayerDrag(Yaw, HalfX, HalfZ, Height, Bottom, [.. WorldDragSession.Pose]);
        drag.Follow(this);
        return drag;
    }

    /// <summary>Stands the copy at an engine place and turn, as moved by a player, and returns its pose in renderer axes.</summary>
    internal (Vector3 Translation, Quaternion Rotation) Stand(double x, double y, double z, double yaw)
    {
        var place = (Translation: new Vector3((float)x, (float)y, (float)-z),
            Rotation: Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-yaw));
        Set.Place(Index, place.Translation, place.Rotation, true);
        return place;
    }

    /// <summary>Measures a copy from its model's shape and its own scale.</summary>
    internal static WorldCarryItem<TSet> Of(TSet set, int index, WorldCarryShape shape)
    {
        var scale = Vector3.Abs(set.Scale(index));
        var size = (shape.Max - shape.Min) * scale;
        double halfX = size.X / 2, halfZ = size.Z / 2;
        var kind = WorldAssetPhysics.Kind(set.Asset);
        // A rooted plant comes out with its clod of earth.
        (double, double)? root = kind == 2 ? WorldAssetPhysics.RootBall(halfX, halfZ, size.Y) : null;
        var mass = WorldAssetPhysics.Mass(set.Asset, size.X, size.Y, size.Z) +
            (root is null ? 0 : WorldAssetPhysics.RootBallMass(halfX, halfZ, size.Y));
        var reach = shape.Reach * Math.Max(scale.X, scale.Z);
        return new(set, index, kind, halfX, halfZ, size.Y, shape.Min.Y * set.Scale(index).Y,
            reach > 0 ? reach : double.PositiveInfinity, root, mass);
    }
}
