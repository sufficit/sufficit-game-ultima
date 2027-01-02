using System.Numerics;

namespace Ultima.Terrain;

/// <summary>Chooses which scattered copy a player lifts. The view supplies the shapes and tells whether the way is clear.</summary>
internal static class WorldCarryChoice
{
    // The largest garden object is well inside this square; most copies stop here.
    private const float Around = 8;

    // The player looks for the object from this height above the feet, and the way ends just short of it.
    private const float SightHeight = .74f, SightGap = .04f;

    /// <summary>
    /// The way from the player's eyes to the point the hands go to (renderer axes), which must hold nothing solid;
    /// null when the point is too close for anything to stand between. The player's place is in engine axes.
    /// </summary>
    internal static (Vector3 Eye, Vector3 Direction, float Length)? Sight(double x, double feet, double z, Vector3 point)
    {
        var eye = new Vector3((float)x, (float)feet, (float)-z) + new Vector3(0, SightHeight, 0);
        var path = point - eye;
        var length = path.Length() - SightGap;
        return length <= 0 ? null : (eye, Vector3.Normalize(path), length);
    }

    /// <summary>
    /// Whether an object can stand in that way: a scattered copy with a collision shape, or an object placed on the
    /// map whose asset blocks. Anything else, such as the ground, never does.
    /// </summary>
    internal static bool Blocks(WorldScatterSet? set, string? placedAsset) => set is not null
        ? set.Shape is not null : placedAsset is not null && WorldObstacleRules.Label(placedAsset, true) is not null;

    /// <summary>Only the garden's own scatters have ids the server accepts; workshop objects follow the world journal.</summary>
    internal static bool Carriable(WorldScatterSet set) => WorldAssetPhysics.Kind(set.Asset) > 0 &&
        (set.ResourceId(0).StartsWith("catalog:", StringComparison.Ordinal) || set.ResourceId(0).StartsWith("scenery:", StringComparison.Ordinal));

    /// <summary>One copy with its measures, or null when it cannot be lifted.</summary>
    internal static WorldCarryItem<TSet>? Item<TSet>(TSet set, int index) where TSet : WorldScatterSet =>
        Carriable(set) && set.CarryShape is { } shape ? WorldCarryItem<TSet>.Of(set, index, shape) : null;

    /// <summary>
    /// The pointed copy, or the best one in front of the player, with the point the hands go to (renderer axes, Z
    /// mirrored). The player's place and yaw are in engine axes. Returns null when nothing can be reached.
    /// </summary>
    internal static (WorldCarryItem<TSet> Item, Vector3 Point)? Select<TSet>(IEnumerable<TSet> sets,
        double x, double feet, double z, double yaw, (TSet Set, int Index, Vector3 Point)? pointer,
        Func<WorldCarryItem<TSet>, Vector3, bool> clear) where TSet : WorldScatterSet
    {
        var items = new List<(WorldCarryItem<TSet> Item, Vector3 Point)>();
        var values = new List<double>();
        var player = new Vector3((float)x, (float)feet, (float)-z);
        foreach (var set in sets)
        {
            if (pointer is { } aim && aim.Set != set || !Carriable(set)) continue;
            for (var i = 0; i < set.Count; i++)
            {
                if (pointer is { } hit && hit.Index != i) continue;
                var place = set.Translation(i);
                if (!set.IsShown(i) || Math.Abs(place.X - player.X) > Around || Math.Abs(place.Z - player.Z) > Around) continue;
                if (set.CarryShape is not { } shape) break;
                var item = WorldCarryItem<TSet>.Of(set, i, shape);
                var point = pointer?.Point ?? NearestOn(set, i, shape, player);
                items.Add((item, point));
                values.AddRange([point.X, point.Y, -point.Z, 0, Math.Max(2 * Math.Max(item.HalfX, item.HalfZ), item.Height), item.Height, item.Kind]);
            }
        }
        double[] packed = [.. values];
        if (pointer is { } aimed) yaw = Math.Atan2(aimed.Point.X - x, -aimed.Point.Z - z);
        while (true)
        {
            var index = WorldCarry.Select(x, feet, z, yaw, packed, surfaceContact: true);
            if (index < 0) return null;
            if (clear(items[index].Item, items[index].Point)) return items[index];
            // Something stands in the way: try the next best one.
            packed[index * WorldCarry.CandidateStride + 6] = 0;
        }
    }

    // The player projected onto the copy's turned footprint, at half its height.
    private static Vector3 NearestOn(WorldScatterSet set, int index, WorldCarryShape shape, Vector3 player)
    {
        var (rotation, scale) = (set.Rotation(index), set.Scale(index));
        var local = Vector3.Transform(player - set.Translation(index), Quaternion.Inverse(rotation)) / scale;
        local = Vector3.Clamp(local, shape.Min, shape.Max) with { Y = (shape.Min.Y + shape.Max.Y) / 2 };
        return Vector3.Transform(local * scale, rotation) + set.Translation(index);
    }
}
