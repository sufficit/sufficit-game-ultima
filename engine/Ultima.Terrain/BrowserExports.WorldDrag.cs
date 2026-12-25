using System.Runtime.InteropServices.JavaScript;

namespace Ultima.Terrain;

internal static partial class BrowserExports
{
    private static readonly WorldDragSession Drag = new();

    private static bool DragActive => Drag.Active;

    [JSExport]
    internal static void AimGardenGrip(double offsetX, double offsetZ, double yaw) => Drag.Aim(offsetX, offsetZ, yaw);

    [JSExport]
    internal static double[] GardenDragImpact() => Drag.Impact;

    [JSExport]
    internal static double[] GardenDragPose() => WorldDragSession.Pose;

    [JSExport]
    internal static bool CanReachGardenContact(double dx, double dz) => WorldDrag.CanReachContact(dx, dz);

    [JSExport]
    internal static bool BeginGardenDrag(double mass, double objectX, double objectZ, double objectYaw,
        double playerX, double playerZ, double playerYaw, double contactX, double contactZ)
    {
        if (Carry.Active || !Drag.TryBegin(mass, CarryCapacity(), objectX, objectZ, objectYaw,
            playerX, playerZ, playerYaw, contactX, contactZ)) return false;
        _player.Posture.CancelJumpInput();
        _player.Movement.Stop();
        _player.AuthoredLayers.Gestures.Reset();
        return true;
    }

    private static void EndGardenDrag()
    {
        if (Drag.End()) _player.Movement.Stop();
    }

    /// <summary>Returns player delta X/Z, object base height, yaw facing the load, object delta X/Z and yaw delta, then torso, shoulder, elbow and finger angles in radians.</summary>
    [JSExport]
    internal static double[] MoveGardenDrag(double x, double y, double z, double objectX, double objectZ, double objectYaw,
        double halfX, double halfZ, double height, double bottom, double fx, double fz, double inputX, double inputZ,
        double delta, bool tunnels, double[] obstacles)
    {
        (fx, fz) = PlayerForward(fx, fz);
        return Drag.Move(_player.Movement, _player.Posture, _ground.Surface, _ground.Volumes, _ground.Palette, _player.Body.KneeHeight, x, y, z, objectX, objectZ, objectYaw,
            halfX, halfZ, height, bottom, fx, fz, inputX, inputZ, delta, tunnels, obstacles);
    }
}
