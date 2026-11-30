namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Game defaults from game-core.js: behind the player, slightly above, 7.5 m away, zoom up to 40 m.
    private const double PlayerHeight = 1.75, MaxZoom = 40;
    private double _alpha = -Math.PI / 2, _beta = 1.12, _radius = 7.5;
    private double _dragX, _dragY, _wheel;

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
        var frame = BrowserExports.AdvanceCamera(_alpha, _beta, _radius, MaxZoom, delta, false, 0, 0,
            _dragX, _dragY, _wheel, BrowserExports.Height(_x, _z));
        (_dragX, _dragY, _wheel) = (0, 0, 0);
        (_alpha, _beta, _radius) = (frame[0], frame[1], frame[6]);
        double targetY = frame[8] + PlayerHeight / 2, offsetX = frame[3], offsetY = frame[4], offsetZ = frame[5];
        var length = Math.Sqrt(offsetX * offsetX + offsetY * offsetY + offsetZ * offsetZ);
        var distance = _radius;
        // The same ground and tunnel march as the Babylon.js path, without its mesh hits yet.
        if (length > 1e-6)
            distance = Math.Min(distance, BrowserExports.TraceCameraGround(_x, targetY, _z, offsetX / length,
                offsetY / length, offsetZ / length, length, length, false, double.NaN));
        var camera = _renderer.Camera;
        camera.Target = ToGraphics(_x, targetY, _z);
        // Babylon.js orbits with alpha in its left-handed frame; mirroring Z negates it.
        camera.Alpha = (float)-_alpha;
        camera.Beta = (float)_beta;
        camera.Radius = (float)Math.Max(.12, distance);
        camera.Far = 400;
    }
}
