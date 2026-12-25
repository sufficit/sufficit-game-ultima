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

    /// <summary>The arm pose of this drag: torso, shoulder, elbow and finger angles change with the push.</summary>
    internal double[] Pose { get; } = pose;

    /// <summary>The object left its place at least once since it was gripped.</summary>
    internal bool Moved { get; private set; }

    /// <summary>The last step moved the object.</summary>
    internal bool Pulled { get; private set; }

    /// <summary>The last step walked along the held face: the hands moved and the object stayed.</summary>
    internal bool Slid { get; private set; }

    /// <summary>The player's step: engine x, z, body yaw and distance walked.</summary>
    internal double[] Step { get; } = new double[4];

    /// <summary>Takes the object's present place; another player may have moved it.</summary>
    internal void Follow(double x, double y, double z) => (X, Y, Z) = (x, y, z);

    /// <summary>Leaves the player and the object where they are.</summary>
    internal double[] Stay(PlayerSimulation body)
    {
        (Step[0], Step[1], Step[2], Step[3]) = (body.X, body.Z, body.Yaw, 0);
        Pulled = Slid = false;
        return Step;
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
        if (Slid) return Step;
        Follow(X + frame[4], frame[2] - Bottom, Z + frame[5]);
        Yaw += frame[6];
        Pulled = Moved = true;
        return Step;
    }
}
