using Microsoft.AspNetCore.Components.Web;
using Ultima.Terrain;

namespace Ultima.Pages;

public partial class GraphicsGame
{
    // Game defaults from game-core.js: behind the player, slightly above, 7.5 m away, zoom up to 40 m.
    private const double PlayerHeight = 1.75, MaxZoom = 40;
    private double _alpha = -Math.PI / 2, _beta = 1.12, _radius = 7.5;
    private double _dragX, _dragY, _wheel;
    private bool _dragging;

    // The engine's camera rules (PlayerCamera): orbit, pitch limits, zoom easing and the ground trace.
    private void AdvanceCamera(double delta)
    {
        if (_renderer is null) return;
        var floor = BrowserExports.Height(_x, _z);
        var frame = BrowserExports.AdvanceCamera(_alpha, _beta, _radius, MaxZoom, delta, false, 0, 0,
            _dragX, _dragY, _wheel, floor);
        (_dragX, _dragY, _wheel) = (0, 0, 0);
        (_alpha, _beta) = (frame[0], frame[1]);
        double targetX = _x, targetY = frame[8] + PlayerHeight / 2, targetZ = _z;
        double offsetX = frame[3], offsetY = frame[4], offsetZ = frame[5];
        var length = Math.Sqrt(offsetX * offsetX + offsetY * offsetY + offsetZ * offsetZ);
        var wanted = frame[6];
        _radius = wanted;
        if (length > 1e-6)
        {
            // The same ground and tunnel march as the Babylon.js path, without its mesh hits yet.
            var limit = BrowserExports.TraceCameraGround(targetX, targetY, targetZ, offsetX / length, offsetY / length,
                offsetZ / length, length, length, false, double.NaN);
            wanted = Math.Min(wanted, limit);
        }
        var camera = _renderer.Camera;
        camera.Target = ToGraphics(targetX, targetY, targetZ);
        // Babylon.js orbits with alpha in its left-handed frame; mirroring Z negates it.
        camera.Alpha = (float)-_alpha;
        camera.Beta = (float)_beta;
        camera.Radius = (float)Math.Max(.12, wanted);
        camera.Far = 400;
    }

    private void PointerDown(PointerEventArgs e) => _dragging = e.Buttons != 0;

    private void PointerUp(PointerEventArgs e) => _dragging = false;

    private void PointerMove(PointerEventArgs e)
    {
        if (!_dragging) return;
        _dragX += e.MovementX;
        _dragY += e.MovementY;
    }

    private void Wheel(WheelEventArgs e) => _wheel += e.DeltaY;
}
