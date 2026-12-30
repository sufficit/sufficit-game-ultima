using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// How far the camera may sit from its target: the nearest object, then the ground and the tunnels, then the solid
/// boxes of a room. It uses no renderer type.
/// </summary>
internal static class WorldCameraReach
{
    /// <summary>
    /// Distance allowed from a target along an offset of the given length, in engine coordinates, never more than the
    /// length. <paramref name="room"/> is null outdoors; <paramref name="floor"/> and <paramref name="kneeHeight"/>
    /// choose the tunnel floor the player stands on.
    /// </summary>
    internal static double Allowed(WorldGround ground, PlayerObstacles obstacles, WorldRoomSolids? room, double floor, double kneeHeight,
        double x, double y, double z, double offsetX, double offsetY, double offsetZ, double length)
    {
        // The probe reaches one clearance past the eye, so a surface is met before the eye crosses it.
        var probe = length + PlayerCameraTrace.Clearance;
        var (dx, dy, dz) = (offsetX / length, offsetY / length, offsetZ / length);
        // The obstacles are kept in the renderer's axes, with Z mirrored.
        var hit = obstacles.CameraHit(new Vector3((float)x, (float)y, (float)-z), new Vector3((float)dx, (float)dy, (float)-dz), (float)probe);
        var reach = Math.Min(length, ground.LimitCamera(x, y, z, dx, dy, dz, probe, Math.Min(probe, hit),
            ground.Edits.HasTunnels, floor, kneeHeight));
        return room?.CameraReach(x, y, z, dx, dy, dz, reach) ?? reach;
    }
}
