using System.Numerics;

namespace Ultima.Terrain.Graphics;

internal sealed partial class GraphicsGameScene
{
    // One drawn blocking copy the camera must not look through, with a sphere around it to skip distant ones.
    private readonly record struct CameraBlocker(GraphicsObstacleShape Shape, Vector3 Translation, Quaternion Rotation, Vector3 Scale,
        Vector3 Center, float Radius);

    // Rebuilt with the player's obstacles; empty inside a building, which has its own camera boxes.
    private readonly List<CameraBlocker> _cameraBlockers = [];

    private void AddCameraBlocker(GraphicsObstacleShape shape, Vector3 translation, Quaternion rotation, Vector3 scale)
    {
        var (min, max) = shape.WorldBounds(translation, rotation, scale);
        _cameraBlockers.Add(new(shape, translation, rotation, scale, (min + max) / 2, (max - min).Length() / 2));
    }

    // How far the camera may sit from a target (engine coordinates) along an offset: the nearest blocking mesh, then
    // the ground and tunnel march. The probe reaches one clearance past the eye, as in the Babylon.js game, so a
    // surface is met before the eye crosses it.
    private double CameraReach(double x, double y, double z, double offsetX, double offsetY, double offsetZ, double length,
        bool tunnels, double floor)
    {
        var probe = length + BrowserExports.CameraClearance();
        var origin = ToGraphics(x, y, z);
        var direction = ToGraphics(offsetX / length, offsetY / length, offsetZ / length);
        var hit = (float)probe;
        foreach (var blocker in _cameraBlockers)
        {
            var toCenter = blocker.Center - origin;
            var nearest = origin + direction * Math.Clamp(Vector3.Dot(toCenter, direction), 0, hit);
            if (Vector3.DistanceSquared(nearest, blocker.Center) > blocker.Radius * blocker.Radius) continue;
            hit = blocker.Shape.Hit(origin, direction, hit, blocker.Translation, blocker.Rotation, blocker.Scale);
        }
        return Math.Min(length, BrowserExports.TraceCameraGround(x, y, z, offsetX / length, offsetY / length, offsetZ / length,
            probe, Math.Min(probe, hit), tunnels, floor));
    }
}
