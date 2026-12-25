namespace Ultima.Terrain;

// The camera that follows one player.
internal sealed partial class PlayerSession
{
    private readonly double[] _cameraFrame = new double[12];

    /// <summary>
    /// Advances the camera after the body's step: orbit, pitch limits, zoom easing and the floor it follows. A view with
    /// a fixed target stops here; the others continue with <see cref="SolveCamera"/>.
    /// </summary>
    internal void AdvanceCamera(PlayerSimulation body, PlayerCameraRig camera, WorldGround ground, double maxZoom, double delta)
    {
        // The floor under the player: the feet once the character frame solved them (a tunnel gallery), else the ground.
        var floor = double.IsFinite(body.Feet) ? body.Feet - PlayerSimulation.StandGap : ground.Surface.Height(body.X, body.Z);
        Camera.Advance(_cameraFrame, camera.Alpha, camera.Beta, camera.Radius, maxZoom, delta, body.Frozen,
            body.Axis(4), body.Axis(5), camera.DragX, camera.DragY, camera.Wheel, floor);
        _cameraFrame[11] = Body.CameraTargetHeight;
        camera.Take(_cameraFrame, floor);
    }

    /// <summary>Places the camera's eye and target around the body, shortened by what <paramref name="reach"/> finds.</summary>
    internal void SolveCamera(PlayerSimulation body, PlayerCameraRig camera, PlayerCameraReach reach)
        => camera.Solve(body, PlayerCameraTrace.EyeOffset(Body.EyeHeight, 0, 0), reach);
}
