using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    /// <summary>Turns a character's yaw toward <paramref name="target"/> along the shorter arc.</summary>
    [JSExport]
    internal static double TurnCharacterYaw(double current, double target, double delta, double rate)
        => PlayerTurn.Toward(current, target, delta, rate);

    // The body snaps to the heading during a pivot and in the aimed close view.
    // Otherwise it follows the travel heading smoothly.
    private static double PlayerBodyYaw(double facing, double heading, bool pivoting, double delta) =>
        !double.IsFinite(heading) ? facing
        : pivoting || _player.Camera.View == PlayerCameraView.Close ? heading
        : PlayerTurn.Toward(facing, heading, delta, PlayerTurn.BodyRate);

    // In the close view the aim yaw replaces the camera's forward direction.
    private static (double X, double Z) PlayerForward(double forwardX, double forwardZ)
    {
        if (_player.Camera.View != PlayerCameraView.Close) return (forwardX, forwardZ);
        var (sin, cos) = Math.SinCos(_player.Camera.AimYaw);
        return (sin, cos);
    }
}
