namespace Ultima.Terrain;

// How one player walks, turns and pulls a load over the ground.
internal sealed partial class PlayerSession
{
    private readonly double[] _walk = new double[5];

    /// <summary>One walking step: x, z, body yaw to apply, distance walked and 1 during a pivot.</summary>
    internal double[] Walk(WorldGround world, double x, double y, double z, double facing, double forwardX, double forwardZ,
        double keyX, double keyZ, double analogX, double analogZ, bool sprint, double delta, bool hasTunnels)
    {
        (forwardX, forwardZ) = Forward(forwardX, forwardZ);
        (_walk[0], _walk[1], _walk[2], _walk[3]) = Movement.Advance(x, Posture.FeetAt(y), z, facing, forwardX, forwardZ,
            keyX, keyZ, analogX, analogZ, sprint, delta, world.Surface, world.Volumes, hasTunnels, aimYaw: Camera.AimYaw);
        _walk[4] = Movement.PivotProgress >= 0 ? 1 : 0;
        _walk[2] = BodyYaw(facing, _walk[2], _walk[4] == 1, delta);
        return _walk;
    }

    /// <summary>One step with the gripped load; see <see cref="WorldDragSession"/> for the layout.</summary>
    internal double[] MoveDrag(WorldGround world, double x, double y, double z, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double height, double bottom, double fx, double fz, double inputX, double inputZ,
        double delta, bool tunnels, ReadOnlySpan<double> obstacles)
    {
        (fx, fz) = Forward(fx, fz);
        return Drag.Move(Movement, Posture, world.Surface, world.Volumes, world.Palette, Body.KneeHeight, x, y, z,
            objectX, objectZ, objectYaw, halfX, halfZ, height, bottom, fx, fz, inputX, inputZ, delta, tunnels, obstacles);
    }

    // The body snaps to the heading during a pivot and in the aimed close view.
    // Otherwise it follows the travel heading smoothly.
    private double BodyYaw(double facing, double heading, bool pivoting, double delta) =>
        !double.IsFinite(heading) ? facing
        : pivoting || Camera.View == PlayerCameraView.Close ? heading
        : PlayerTurn.Toward(facing, heading, delta, PlayerTurn.BodyRate);

    // In the close view the aim yaw replaces the camera's forward direction.
    private (double X, double Z) Forward(double forwardX, double forwardZ)
    {
        if (Camera.View != PlayerCameraView.Close) return (forwardX, forwardZ);
        var (sin, cos) = Math.SinCos(Camera.AimYaw);
        return (sin, cos);
    }
}
