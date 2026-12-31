using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// One object lifted by the player: the reach, the moment it leaves its place, where it rides between the palms
/// and where it is put down. Simulation space, no renderer type: the scene measures the palms and shows the result.
/// </summary>
internal sealed class PlayerCarry(double halfX, double halfZ, double height, double bottom)
{
    private double _fromX, _fromY, _fromZ, _fromYaw;

    internal double HalfX => halfX;
    internal double HalfZ => halfZ;

    /// <summary>The pose of <see cref="WorldCarry.Advance"/>; it stops changing once the lift is complete.</summary>
    internal double[] Pose { get; } = new double[WorldCarry.PoseLength];

    /// <summary>Yaw added to the left and right shoulder so each palm rests on the object.</summary>
    internal double[] Closure { get; } = new double[2];

    internal bool Attached { get; private set; }

    /// <summary>The lift is complete: the object can be put down.</summary>
    internal bool Settled { get; private set; }

    /// <summary>The hands have the object, which still has to leave its place through <see cref="Take"/>.</summary>
    internal bool Ready => !Attached && Pose[0] != 0;

    /// <summary>Where the object stood, or null while it has not left its place.</summary>
    internal WorldCarryOrigin? Origin { get; private set; }

    internal double X { get; private set; }
    internal double Y { get; private set; }
    internal double Z { get; private set; }
    internal double Yaw { get; private set; }

    /// <summary>Advances the lift. True while the arms still move, when the hands have to be closed again.</summary>
    internal bool Advance(WorldCarry lift, double delta)
    {
        if (Settled) return false;
        lift.Advance(delta, Pose);
        Settled = Pose[0] != 0 && Pose[5] >= 1;
        return true;
    }

    /// <summary>Turns one shoulder (0 left, 1 right) from the horizontal vector between it and its palm.</summary>
    internal void Close(int side, double armX, double armZ, double yaw, double shoulderHalf)
    {
        var (sin, cos) = Math.SinCos(yaw);
        var sign = side == 0 ? 1 : -1;
        Closure[side] = sign * Pose[8] * WorldCarry.GripClosure(sign * (armX * cos - armZ * sin), armX * sin + armZ * cos,
            Closure[side] * sign, shoulderHalf, Pose[9]);
    }

    /// <summary>Turns both shoulders until each palm rests on the object instead of hanging beside it. Engine space.</summary>
    internal void CloseHands(Vector3 leftShoulder, Vector3 rightShoulder, Vector3 leftPalm, Vector3 rightPalm, double yaw)
    {
        var shoulderHalf = double.Hypot(rightShoulder.X - leftShoulder.X, rightShoulder.Z - leftShoulder.Z) / 2;
        Vector3 left = leftPalm - leftShoulder, right = rightPalm - rightShoulder;
        Close(0, left.X, left.Z, yaw, shoulderHalf);
        Close(1, right.X, right.Z, yaw, shoulderHalf);
    }

    /// <summary>The object leaves the place where it was standing.</summary>
    internal void Take(double x, double y, double z, double yaw)
    {
        (_fromX, _fromY, _fromZ, _fromYaw) = (X, Y, Z, Yaw) = (x, y, z, yaw);
        Attached = true;
    }

    /// <summary>
    /// The object leaves its place once the hands have it, and blocks nobody from then on. A plant still in the ground
    /// leaves bare soil behind. Returns where it stood in the frame it leaves, null in every other frame.
    /// </summary>
    internal WorldCarryOrigin? TakeWhenReady<TSet>(WorldCarryItem<TSet> item, WorldRootHollows hollows, double nowMs) where TSet : WorldScatterSet
    {
        if (!Ready) return null;
        Origin = WorldCarryOrigin.Of(item);
        var from = Origin.Translation;
        Take(from.X, from.Y, -from.Z, item.Yaw);
        if (Origin.Uprooted && item.Root is { } root) hollows.Uproot(item.Id, X, Y, Z, item.Bottom, root.Radius, nowMs);
        return Origin;
    }

    /// <summary>
    /// An interrupted carry: the object goes back where it was lifted, a plant this lift uprooted into the ground again.
    /// Returns whether a plant was replanted, so its bare soil is gone. An object still in its place stays there.
    /// </summary>
    internal bool Return<TSet>(WorldCarryItem<TSet> item, WorldRootHollows hollows) where TSet : WorldScatterSet
    {
        if (Origin is not { } origin) return false;
        if (origin.Uprooted) hollows.Replant(item.Id);
        origin.Return(item);
        return origin.Uprooted;
    }

    /// <summary>Places the object between the two palms, in engine space, and stands the garden's copy there.</summary>
    internal void Hold<TSet>(WorldCarryItem<TSet> item, Vector3 leftPalm, Vector3 rightPalm, double yaw) where TSet : WorldScatterSet
    {
        Hold(leftPalm, rightPalm, yaw);
        item.Stand(X, Y, Z, Yaw);
    }

    /// <summary>Places the object between the two palms, in engine space.</summary>
    internal void Hold(Vector3 leftPalm, Vector3 rightPalm, double yaw)
    {
        var middle = (leftPalm + rightPalm) / 2;
        Hold(middle.X, middle.Y, middle.Z, yaw);
    }

    /// <summary>Places the object between the palms, given their middle point and the way the player faces.</summary>
    internal void Hold(double palmX, double palmY, double palmZ, double yaw)
    {
        // Only a deep object is pushed out to clear the chest.
        var outside = Math.Max(0, Math.Min(halfX, halfZ) - .22);
        var (sin, cos) = Math.SinCos(yaw);
        var lift = Pose[5];
        X = double.Lerp(_fromX, palmX + sin * outside, lift);
        Y = double.Lerp(_fromY, palmY - height * .28 - bottom, lift);
        Z = double.Lerp(_fromZ, palmZ + cos * outside, lift);
        Yaw = _fromYaw + lift * Math.IEEERemainder(yaw + (halfZ > halfX ? Math.PI / 2 : 0) - _fromYaw, 2 * Math.PI);
    }

    /// <summary>
    /// Puts the object on the ground at a <see cref="WorldCarry.DropSite"/>. False, with the object still in the
    /// hands, when the ground is uneven or something solid is in the way.
    /// </summary>
    internal bool PutDown(double[] site, double feet, Func<double, double, double> floor, ReadOnlySpan<double> obstacles)
    {
        double x = site[0], z = site[1], hx = site[3], hz = site[4];
        ReadOnlySpan<double> ground = [floor(x, z), floor(x - hx, z - hz), floor(x + hx, z - hz), floor(x - hx, z + hz), floor(x + hx, z + hz)];
        var level = WorldCarry.DropHeight(x, z, hx, hz, height, feet, ground, obstacles);
        if (!double.IsFinite(level)) return false;
        // The journal keeps millimetres; placing the same values keeps every client identical.
        (X, Y, Z, Yaw) = (Math.Round(x, 3), Math.Round(level - bottom, 3), Math.Round(z, 3), site[2]);
        return true;
    }
}
