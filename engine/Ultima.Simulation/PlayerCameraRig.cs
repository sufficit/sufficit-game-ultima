namespace Ultima.Terrain;

/// <summary>
/// The local player's camera, independent of any renderer: the look input it gathers, its orbit and the resulting eye
/// and target. A view copies them to its own camera; the player walks along <see cref="ForwardX"/> and
/// <see cref="ForwardZ"/>. Engine (left-handed) coordinates.
/// </summary>
internal sealed class PlayerCameraRig
{
    // Behind the player, slightly above, 7.5 m away.
    internal const double DefaultAlpha = -Math.PI / 2, DefaultBeta = 1.12, DefaultRadius = 7.5;
    internal const double BodyHeight = 1.75, MaxZoom = 40;

    /// <summary>The farthest distance drawn outdoors, and the shortest orbit a view may be asked for, in metres.</summary>
    internal const double FarPlane = 400, MinimumOrbit = .01;

    private const double RoomMinimumZoom = 3.8, RoomZoomFactor = 1.5;

    internal double Alpha = DefaultAlpha, Beta = DefaultBeta, Radius = DefaultRadius;
    internal PlayerCameraView View;

    /// <summary>Pointer drag in CSS pixels and wheel delta gathered since the last frame.</summary>
    internal double DragX, DragY, Wheel;

    /// <summary>The floor under the player on the last frame, without the foot gap.</summary>
    internal double Floor { get; private set; }

    internal double EyeX { get; private set; }
    internal double EyeY { get; private set; }
    internal double EyeZ { get; private set; }
    internal double TargetX { get; private set; }
    internal double TargetY { get; private set; }
    internal double TargetZ { get; private set; }

    /// <summary>Distance from the target in the orbit view, already shortened by what blocks it.</summary>
    internal double Distance { get; private set; } = DefaultRadius;

    /// <summary>False when the eye is inside the player's own body.</summary>
    internal bool ShowsBody { get; private set; } = true;

    /// <summary>Horizontal part of the last solved view, the direction the movement input follows.</summary>
    internal double ForwardX { get; private set; }
    internal double ForwardZ { get; private set; } = 1;

    private double _offsetX, _offsetY, _offsetZ, _followFloor, _pitch, _closeHeight;

    /// <summary>The orbit angle that puts the camera behind a player facing this way.</summary>
    internal static double Behind(double yaw) => DefaultAlpha - yaw;

    /// <summary>How far the zoom goes: <see cref="MaxZoom"/> outdoors, or a limit from the room's own camera distance.</summary>
    internal static double ZoomLimit(double? roomRadius)
        => roomRadius is { } radius ? Math.Max(RoomMinimumZoom, radius * RoomZoomFactor) : MaxZoom;

    /// <summary>
    /// Whether the target is a subject the lens can focus on. The first person target is only a point one metre ahead:
    /// focusing on it would blur the whole view. A room without walking always has a fixed subject.
    /// </summary>
    internal bool FocusesSubject(bool fixedTarget) => fixedTarget || View != PlayerCameraView.FirstPerson;

    /// <summary>The nearest distance drawn, in metres: shorter when the eye is at or close to the body.</summary>
    internal double NearPlane => View == PlayerCameraView.Rear ? .06 : .04;

    /// <summary>
    /// The solved view as an orbit around the target: angle around Y from +X towards +Z, angle from +Y, and distance.
    /// The close views are solved as an eye and a target, so theirs is measured from those two points.
    /// </summary>
    internal (double Alpha, double Beta, double Radius) Orbit()
    {
        if (View == PlayerCameraView.Rear) return (Alpha, Beta, Distance);
        var (x, y, z) = (EyeX - TargetX, EyeY - TargetY, EyeZ - TargetZ);
        var radius = Math.Max(Math.Sqrt(x * x + y * y + z * z), MinimumOrbit);
        return (Math.Atan2(z, x), Math.Acos(Math.Clamp(y / radius, -1, 1)), radius);
    }

    /// <summary>Back to the default orbit.</summary>
    internal void Reset() => (Alpha, Beta, Radius, View) = (DefaultAlpha, DefaultBeta, DefaultRadius, PlayerCameraView.Rear);

    /// <summary>
    /// The view on entering a room: behind a player who walks in it, facing <paramref name="walkerYaw"/>, or the room's
    /// own angle when nobody walks there (null). Height and distance are always the room's.
    /// </summary>
    internal void EnterRoom(double alpha, double beta, double radius, double? walkerYaw)
        => (Alpha, Beta, Radius, View) = (walkerYaw is { } yaw ? Behind(yaw) : alpha, beta, radius, PlayerCameraView.Rear);

    /// <summary>Takes one frame of the camera rules (<see cref="PlayerCamera.Advance"/>) and spends the look input.</summary>
    internal void Take(ReadOnlySpan<double> frame, double floor)
    {
        (DragX, DragY, Wheel) = (0, 0, 0);
        (Alpha, Beta, Radius) = (frame[0], frame[1], frame[6]);
        (_offsetX, _offsetY, _offsetZ) = (frame[3], frame[4], frame[5]);
        (_followFloor, _pitch, _closeHeight) = (frame[8], frame[9], frame[11]);
        Floor = floor;
    }

    /// <summary>
    /// Places the eye and the target around the body. <paramref name="eyeHeight"/> is the first-person eye above the feet.
    /// </summary>
    internal void Solve(PlayerSimulation body, double eyeHeight, PlayerCameraReach reach)
    {
        ShowsBody = true;
        if (View == PlayerCameraView.FirstPerson)
        {
            var yaw = PlayerCameraTrace.FirstPersonYaw(Alpha);
            (EyeX, EyeY, EyeZ) = (body.X, Floor + PlayerSimulation.StandGap + eyeHeight, body.Z);
            (TargetX, TargetY, TargetZ) = (EyeX + Math.Sin(yaw) * Math.Cos(_pitch), EyeY - Math.Sin(_pitch), EyeZ + Math.Cos(yaw) * Math.Cos(_pitch));
            ShowsBody = false;
        }
        else
        {
            var length = Math.Sqrt(_offsetX * _offsetX + _offsetY * _offsetY + _offsetZ * _offsetZ);
            var close = View == PlayerCameraView.Close;
            (TargetX, TargetY, TargetZ) = (body.X, _followFloor + (close ? _closeHeight : BodyHeight / 2), body.Z);
            var allowed = length > 1e-6 ? reach(TargetX, TargetY, TargetZ, _offsetX, _offsetY, _offsetZ, length) : double.PositiveInfinity;
            if (close)
            {
                // Over the shoulder, pulled in by what blocks it.
                var fraction = length > 1e-6 ? Math.Min(1, allowed / length) : 1;
                (EyeX, EyeY, EyeZ) = (TargetX + _offsetX * fraction, TargetY + _offsetY * fraction, TargetZ + _offsetZ * fraction);
                ShowsBody = length * fraction >= PlayerCameraTrace.HideBodyDistance;
            }
            else
            {
                Distance = Math.Max(PlayerCameraTrace.MinimumDistance, Math.Min(Radius, allowed));
                var (sinBeta, cosBeta) = Math.SinCos(Beta);
                var (sinAlpha, cosAlpha) = Math.SinCos(Alpha);
                (EyeX, EyeY, EyeZ) = (TargetX + Distance * sinBeta * cosAlpha, TargetY + Distance * cosBeta, TargetZ + Distance * sinBeta * sinAlpha);
            }
        }
        (ForwardX, ForwardZ) = (TargetX - EyeX, TargetZ - EyeZ);
    }
}
