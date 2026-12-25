using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static bool DragActive => _player.Drag.Active;

    [JSExport]
    internal static void AimGardenGrip(double offsetX, double offsetZ, double yaw) => _player.Drag.Aim(offsetX, offsetZ, yaw);

    [JSExport]
    internal static double[] GardenDragImpact() => _player.Drag.Impact;

    [JSExport]
    internal static double[] GardenDragPose() => WorldDragSession.Pose;

    [JSExport]
    internal static bool CanReachGardenContact(double dx, double dz) => WorldDrag.CanReachContact(dx, dz);

    [JSExport]
    internal static bool BeginGardenDrag(double mass, double objectX, double objectZ, double objectYaw,
        double playerX, double playerZ, double playerYaw, double contactX, double contactZ)
    {
        if (_player.Carry.Active || !_player.Drag.TryBegin(mass, CarryCapacity(), objectX, objectZ, objectYaw,
            playerX, playerZ, playerYaw, contactX, contactZ)) return false;
        _player.Posture.CancelJumpInput();
        _player.Movement.Stop();
        _player.AuthoredLayers.Gestures.Reset();
        return true;
    }

    private static void EndGardenDrag()
    {
        if (_player.Drag.End()) _player.Movement.Stop();
    }

    /// <summary>Returns player delta X/Z, object base height, yaw facing the load, object delta X/Z and yaw delta, then torso, shoulder, elbow and finger angles in radians.</summary>
    [JSExport]
    internal static double[] MoveGardenDrag(double x, double y, double z, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double height, double bottom, double fx, double fz, double inputX, double inputZ,
        double delta, bool tunnels, double[] obstacles)
    {
        (fx, fz) = PlayerForward(fx, fz);
        return _player.Drag.Move(_player.Movement, _player.Posture, _world.Ground.Surface, _world.Ground.Volumes, _world.Ground.Palette, _player.Body.KneeHeight, x, y, z, objectX, objectZ, objectYaw,
            halfX, halfZ, height, bottom, fx, fz, inputX, inputZ, delta, tunnels, obstacles);
    }
}
