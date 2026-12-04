namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Game defaults from game-core.js: behind the player, slightly above, 7.5 m away, zoom up to 40 m.
    private const double PlayerHeight = 1.75, MaxZoom = 40;
    private double _alpha = -Math.PI / 2, _beta = 1.12, _radius = 7.5;
    private double _dragX, _dragY, _wheel;
    private int _view;

    /// <summary>Pointer drag in CSS pixels, applied by the game camera on the next frame.</summary>
    internal void Drag(double dx, double dy)
    {
        _dragX += dx;
        _dragY += dy;
    }

    /// <summary>Wheel delta, applied by the game camera on the next frame.</summary>
    internal void Wheel(double delta) => _wheel += delta;

    // The engine's camera rules (PlayerCamera): orbit, pitch limits, zoom easing and the ground trace.
    private void AdvanceCamera(double delta)
    {
        if (_renderer is null) return;
        // The floor under the player: the feet once the character frame solved them (a tunnel gallery), else the ground.
        var tunnels = BrowserExports.WorldEditState()[1] != 0;
        var floor = double.IsFinite(_feet) ? _feet - StandGap : BrowserExports.Height(_x, _z);
        var zoomLimit = _interior is null ? MaxZoom : Math.Max(3.8, _interior.Camera.Radius * 1.5);
        var frame = BrowserExports.AdvanceCamera(_alpha, _beta, _radius, zoomLimit, delta, _frozen, _frozen ? 0 : _input[4], _frozen ? 0 : _input[5],
            _dragX, _dragY, _wheel, floor);
        (_dragX, _dragY, _wheel) = (0, 0, 0);
        (_alpha, _beta, _radius) = (frame[0], frame[1], frame[6]);
        double targetY = frame[8] + PlayerHeight / 2, offsetX = frame[3], offsetY = frame[4], offsetZ = frame[5];
        var length = Math.Sqrt(offsetX * offsetX + offsetY * offsetY + offsetZ * offsetZ);
        var distance = _radius;
        // The same ground and tunnel march as the Babylon.js path, without its mesh hits yet.
        if (length > 1e-6)
            distance = Math.Min(distance, BrowserExports.TraceCameraGround(_x, targetY, _z, offsetX / length,
                offsetY / length, offsetZ / length, length, length, tunnels, floor));
        var camera = _renderer.Camera;
        if (_interior is { Walk: null } interior)
        {
            camera.Target = ToGraphics(interior.Camera.TargetX, interior.Camera.TargetY, interior.Camera.TargetZ);
            camera.Alpha = (float)-_alpha;
            camera.Beta = (float)_beta;
            camera.Radius = (float)_radius;
            return;
        }
        var offset = ToGraphics(offsetX, offsetY, offsetZ);
        if (_interior is not null && length > 1e-6)
            distance = InteriorCameraReach(ToGraphics(_x, targetY, _z), offset, distance);
        camera.Far = 400;
        if (_player is not null) _player.Visible = true;
        if (_view == 0)
        {
            camera.Near = .06f;
            camera.Target = ToGraphics(_x, targetY, _z);
            // Babylon.js orbits with alpha in its left-handed frame; mirroring Z negates it.
            camera.Alpha = (float)-_alpha;
            camera.Beta = (float)_beta;
            camera.Radius = (float)Math.Max(.12, distance);
            return;
        }
        camera.Near = .04f;
        camera.MinRadius = .01f;
        var feet = floor + StandGap;
        if (_view == 1)
        {
            // First person: the engine gives the eye height, the yaw and the pitch; the body is not drawn.
            var first = BrowserExports.FirstPersonView(feet, _alpha, 0, 0);
            double pitch = frame[9], yaw = first[1];
            var eye = ToGraphics(_x, first[0], _z);
            var forward = ToGraphics(Math.Sin(yaw) * Math.Cos(pitch), -Math.Sin(pitch), Math.Cos(yaw) * Math.Cos(pitch));
            Look(camera, eye, eye + forward);
            if (_player is not null) _player.Visible = false;
            return;
        }
        // Close view: over the shoulder, pulled in by the ground trace, hiding the body when the eye enters it.
        double closeY = frame[8] + frame[11];
        var reach = length;
        if (length > 1e-6)
            reach = Math.Min(length, BrowserExports.TraceCameraGround(_x, closeY, _z, offsetX / length, offsetY / length, offsetZ / length, length, length, tunnels, floor));
        var target = ToGraphics(_x, closeY, _z);
        if (_interior is not null && length > 1e-6) reach = InteriorCameraReach(target, offset, reach);
        var fraction = length > 1e-6 ? Math.Min(1, reach / length) : 1;
        Look(camera, target + ToGraphics(offsetX, offsetY, offsetZ) * (float)fraction, target);
        if (_player is not null && BrowserExports.HidesPlayerBody(length * fraction)) _player.Visible = false;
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
    internal int View => _view;

    /// <summary>Switches to the next camera view (the engine's PlayerCamera cycle); frozen players keep theirs.</summary>
    internal void CycleView(bool capture = true)
    {
        if (_frozen) return;
        _view = BrowserExports.CycleCameraView(_yaw);
        _events.Enqueue($"{{\"cameraView\":{{\"view\":{_view},\"capture\":{(capture ? "true" : "false")}}}}}");
    }
}
