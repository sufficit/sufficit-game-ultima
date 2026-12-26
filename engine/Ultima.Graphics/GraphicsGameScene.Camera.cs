namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    private const double PlayerHeight = PlayerCameraRig.BodyHeight;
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
        var zoomLimit = _interior is null ? PlayerCameraRig.MaxZoom : Math.Max(3.8, _interior.Camera.Radius * 1.5);
        _playerSession.AdvanceCamera(_sim, _camera, _world.Ground, zoomLimit, delta);
        var camera = _renderer.Camera;
        // The first person target is a point one metre ahead, not a subject: focusing on it would blur the whole view.
        var focuses = _interior is { Walk: null } || _camera.View != PlayerCameraView.FirstPerson;
        _renderer.Lighting.DepthOfField = focuses ? _depthOfField : 0;
        if (_interior is { Walk: null } interior)
        {
            camera.Target = ToGraphics(interior.Camera.TargetX, interior.Camera.TargetY, interior.Camera.TargetZ);
            camera.Alpha = (float)-_camera.Alpha;
            camera.Beta = (float)_camera.Beta;
            camera.Radius = (float)_camera.Radius;
            return;
        }
        _playerSession.SolveCamera(_sim, _camera, _cameraReach ??= CameraReach);
        camera.Far = 400;
        if (_player is not null) _player.Visible = _camera.ShowsBody;
        var shake = ShakeCamera(camera, delta);
        var target = ToGraphics(_camera.TargetX, _camera.TargetY, _camera.TargetZ) + shake;
        if (_camera.View == PlayerCameraView.Rear)
        {
            camera.Near = .06f;
            camera.Target = target;
            // Babylon.js orbits with alpha in its left-handed frame; mirroring Z negates it.
            camera.Alpha = (float)-_camera.Alpha;
            camera.Beta = (float)_camera.Beta;
            camera.Radius = (float)_camera.Distance;
            return;
        }
        camera.Near = .04f;
        camera.MinRadius = .01f;
        Look(camera, ToGraphics(_camera.EyeX, _camera.EyeY, _camera.EyeZ) + shake, target);
    }

    // Points the orbit camera from an eye to a target (renderer coordinates): alpha π/2 is +Z, beta is from +Y.
    private static void Look(Sufficit.Graphics.WebGpu.OrbitCamera camera, System.Numerics.Vector3 eye, System.Numerics.Vector3 target)
    {
        var offset = eye - target;
        var radius = Math.Max(offset.Length(), .01f);
        camera.Target = target;
        camera.Radius = radius;
        camera.Beta = MathF.Acos(Math.Clamp(offset.Y / radius, -1, 1));
        camera.Alpha = MathF.Atan2(offset.Z, offset.X);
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
