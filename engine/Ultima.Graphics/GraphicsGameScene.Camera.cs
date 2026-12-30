namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // The camera's state and rules belong to the engine; the scene copies the result to the renderer.
    private readonly PlayerCameraRig _camera = new();
    private PlayerCameraReach? _cameraReach;
    private float _depthOfField;

    /// <summary>Pointer drag in CSS pixels, applied by the game camera on the next frame.</summary>
    internal void Drag(double dx, double dy)
    {
        _camera.DragX += dx;
        _camera.DragY += dy;
    }

    /// <summary>Wheel delta, applied by the game camera on the next frame.</summary>
    internal void Wheel(double delta) => _camera.Wheel += delta;

    private void AdvanceCamera(double delta)
    {
        if (_renderer is null) return;
        _playerSession.AdvanceCamera(_sim, _camera, _world.Ground, PlayerCameraRig.ZoomLimit(_interior?.Camera.Radius), delta);
        var camera = _renderer.Camera;
        _renderer.Lighting.DepthOfField = _camera.FocusesSubject(_interior is { Walk: null }) ? _depthOfField : 0;
        if (_interior is { Walk: null } interior)
        {
            camera.Target = ToGraphics(interior.Camera.TargetX, interior.Camera.TargetY, interior.Camera.TargetZ);
            camera.Alpha = (float)-_camera.Alpha;
            camera.Beta = (float)_camera.Beta;
            camera.Radius = (float)_camera.Radius;
            return;
        }
        _playerSession.SolveCamera(_sim, _camera, _cameraReach ??= CameraReach);
        if (_player is not null) _player.Visible = _camera.ShowsBody;
        var shake = ShakeCamera(camera, delta);
        var (alpha, beta, radius) = _camera.Orbit();
        camera.Far = (float)PlayerCameraRig.FarPlane;
        camera.Near = (float)_camera.NearPlane;
        if (_camera.View != PlayerCameraView.Rear) camera.MinRadius = (float)PlayerCameraRig.MinimumOrbit;
        camera.Target = ToGraphics(_camera.TargetX, _camera.TargetY, _camera.TargetZ) + shake;
        // The engine orbits with alpha in its left-handed frame; mirroring Z negates it.
        camera.Alpha = (float)-alpha;
        camera.Beta = (float)beta;
        camera.Radius = (float)radius;
    }

    /// <summary>The camera view: 0 orbit, 1 first person, 2 close, for the measurement probe.</summary>
    internal int View => (int)_camera.View;

    /// <summary>Switches to the next camera view (the engine's PlayerCamera cycle); frozen players keep theirs.</summary>
    internal void CycleView(bool capture = true)
    {
        if (_sim.Frozen) return;
        _camera.View = _playerSession.Camera.Cycle(_sim.Yaw);
        _events.Enqueue($"{{\"cameraView\":{{\"view\":{View},\"capture\":{(capture ? "true" : "false")}}}}}");
    }
}
