using System.Globalization;
using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // Returns the rendered camera and body in the engine's left-handed coordinates.
    private string CameraProbe()
    {
        if (_renderer is null || _player is null) return "null";

        var camera = _renderer.Camera;
        var eye = camera.Position;
        var direction = Vector3.Normalize(camera.Target - eye);
        var body = _player.Translation;
        var yaw = Math.Atan2(direction.X, -direction.Z);
        var left = "null";
        var right = "null";
        if (_rigs.TryGetValue(_player, out var rig))
        {
            (var leftOffset, var rightOffset) = rig.AnkleOffsets(_sim.Yaw);
            left = leftOffset.ToString("R", CultureInfo.InvariantCulture);
            right = rightOffset.ToString("R", CultureInfo.InvariantCulture);
        }

        return FormattableString.Invariant(
            $"{{\"visible\":{(_player.Visible ? "true" : "false")},\"x\":{body.X:R},\"y\":{body.Y:R},\"z\":{-body.Z:R},\"heading\":{_sim.Yaw:R},\"eyeX\":{eye.X:R},\"eyeY\":{eye.Y:R},\"eyeZ\":{-eye.Z:R},\"yaw\":{yaw:R},\"vertical\":{direction.Y:R},\"left\":{left},\"right\":{right}}}");
    }
}
