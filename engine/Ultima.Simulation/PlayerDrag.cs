using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The object the player pushes or pulls along the ground, independent of any renderer. A view tells where its copy
/// is, and shows the copy where the step leaves it. Engine (left-handed) coordinates.
/// </summary>
internal sealed class PlayerDrag(double yaw, double halfX, double halfZ, double height, double bottom, double[] pose)
{
    internal double X { get; private set; }
    internal double Y { get; private set; }
    internal double Z { get; private set; }
    internal double Yaw { get; private set; } = yaw;
    internal double HalfX { get; } = halfX;
    internal double HalfZ { get; } = halfZ;
    internal double Height { get; } = height;

    /// <summary>Height of the lowest point above the object's origin.</summary>
    internal double Bottom { get; } = bottom;

    /// <summary>How far from its origin, on each axis, solids can matter to the next step, whatever way the object faces.</summary>
    internal double Reach => HalfX + HalfZ + .10;

    /// <summary>The arm pose of this drag: torso, shoulder, elbow and finger angles change with the push.</summary>
    internal double[] Pose { get; } = pose;

    /// <summary>The object left its place at least once since it was gripped.</summary>
    internal bool Moved { get; private set; }

    /// <summary>The last step moved the object.</summary>
    internal bool Pulled { get; private set; }

    /// <summary>The last step walked along the held face: the hands moved and the object stayed.</summary>
    internal bool Slid { get; private set; }

    /// <summary>Places of the two palms on the object, x, y, z each, in its own space. A slide moves them.</summary>
    internal double[] Palms { get; } = new double[6];

    /// <summary>The surface under the palms was looked for, once per grip.</summary>
    internal bool PalmsSought { get; private set; }

    /// <summary>Both palms found a surface to rest on.</summary>
    internal bool PalmsRest { get; private set; }

    /// <summary>The player can no longer hold the object; the view has to let it go.</summary>
    internal bool Released { get; private set; }

    /// <summary>The player's step: engine x, z, body yaw and distance walked.</summary>
    internal double[] Step { get; } = new double[4];

    /// <summary>Takes the object's present place; another player may have moved it.</summary>
    internal void Follow(double x, double y, double z) => (X, Y, Z) = (x, y, z);

    /// <summary>Takes the place where the garden's copy stands now.</summary>
    internal void Follow<TSet>(WorldCarryItem<TSet> item) where TSet : WorldScatterSet
    {
        var place = item.Set.Translation(item.Index);
        Follow(place.X, place.Y, -place.Z);
    }

    /// <summary>Stands the garden's copy where the last step pulled the object. False when that step left it in place.</summary>
    internal bool Lead<TSet>(WorldCarryItem<TSet> item) where TSet : WorldScatterSet
    {
        if (Pulled) item.Stand(X, Y, Z, Yaw);
        return Pulled;
    }

    /// <summary>Lets the object rest where it is, in the whole millimetres the journal keeps, so every client agrees.</summary>
    internal void Settle() => (X, Y, Z) = (Math.Round(X, 3), Math.Round(Y, 3), Math.Round(Z, 3));

    /// <summary>
    /// Where one palm wants to rest when the grip begins: around the point the player chose, or on the near side at a
    /// comfortable hand height. <paramref name="middle"/> lies between the shoulders. Engine space.
    /// </summary>
    internal Vector3 PalmGoal(Vector3 shoulder, Vector3 middle, Vector3? contact)
    {
        if (contact is { } chosen) return shoulder + (chosen - middle);
        var top = Y + Bottom + Height;
        return shoulder with { Y = (float)Math.Min(shoulder.Y - .28, top - .25 * Height) };
    }

    /// <summary>
    /// What <see cref="PlayerSession.BindPalms"/> is asked when the grip begins: the point each palm wants, in the load's
    /// own space, then the load's scale. The object takes the given place. Engine space.
    /// </summary>
    internal double[] PalmQuery(Vector3 left, Vector3 right, Vector3? contact, WorldLoadPlace place)
    {
        Follow(place.Translation.X, place.Translation.Y, place.Translation.Z);
        var middle = (left + right) / 2;
        var a = place.Local(PalmGoal(left, middle, contact));
        var b = place.Local(PalmGoal(right, middle, contact));
        return [a.X, a.Y, a.Z, b.X, b.Y, b.Z, place.Scale.X, place.Scale.Y, place.Scale.Z];
    }

    /// <summary>Keeps the answer of <see cref="PlayerSession.BindPalms"/>; an empty or unreachable surface leaves the arms alone.</summary>
    internal void RestPalms(ReadOnlySpan<double> found)
    {
        PalmsSought = true;
        PalmsRest = found.Length == Palms.Length;
        foreach (var value in found) PalmsRest &= double.IsFinite(value);
        if (PalmsRest) found.CopyTo(Palms);
    }

    /// <summary>Where one palm rests now that the object stands in the given place. Side 0 is the left hand. Engine space.</summary>
    internal Vector3 PalmAt(int side, WorldLoadPlace place) =>
        place.World(new((float)Palms[side * 3], (float)Palms[side * 3 + 1], (float)Palms[side * 3 + 2]));

    /// <summary>Leaves the player and the object where they are.</summary>
    internal double[] Stay(PlayerSimulation body)
    {
        (Step[0], Step[1], Step[2], Step[3]) = (body.X, body.Z, body.Yaw, 0);
        Pulled = Slid = false;
        return Step;
    }

    /// <summary>
    /// Whether the object can move with the player this frame. Otherwise both stay where they are, and a player who
    /// lost the footing to hold it lets go; a frozen player keeps the grip.
    /// </summary>
    internal bool Holds(PlayerSimulation body, bool canHandle)
    {
        Released = !body.Frozen && !canHandle;
        if (!body.Frozen && canHandle) return true;
        Stay(body);
        return false;
    }

    /// <summary>Applies one answer of MoveGardenDrag to the object and returns the player's step.</summary>
    internal double[] Take(PlayerSimulation body, double[] frame)
    {
        Stay(body);
        (Pose[1], Pose[2], Pose[3], Pose[7]) = (frame[7], frame[8], frame[9], frame[10]);
        Step[2] = frame[3];
        if (frame[0] == 0 && frame[1] == 0) return Step;
        (Step[0], Step[1], Step[3]) = (body.X + frame[0], body.Z + frame[1], double.Hypot(frame[0], frame[1]));
        Slid = frame[11] != 0;
        if (Slid)
        {
            frame.AsSpan(12, 6).CopyTo(Palms);
            return Step;
        }
        Follow(X + frame[4], frame[2] - Bottom, Z + frame[5]);
        Yaw += frame[6];
        Pulled = Moved = true;
        return Step;
    }
}
