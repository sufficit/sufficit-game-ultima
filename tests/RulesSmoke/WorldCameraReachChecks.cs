using System.Numerics;
using Ultima.Terrain;

// How far the camera may sit is decided with no scene, page or graphics card.
internal static class WorldCameraReachChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround(authored: true);
        var open = new PlayerObstacles();
        double Reach(PlayerObstacles obstacles, WorldRoomSolids? room, double y, double dx, double dy, double dz, double length)
            => WorldCameraReach.Allowed(ground, obstacles, room, 0, .5, 0, y, 0, dx * length, dy * length, dz * length, length);
        static bool Near(double value, double expected) => Math.Abs(value - expected) < 1e-4;

        check("With nothing in the way the camera takes its whole distance", Reach(open, null, 1, 1, 0, 0, 5) == 5);
        check("The ground stops the camera before it", Reach(open, null, 4, 0, -1, 0, 6) is > 3 and < 4);

        // A pyramid around the point three metres along the engine's +Z, which is -Z for the obstacles.
        Vector3 a = new(-1, -1, 0), b = new(1, -1, 0), c = new(0, 1, 0), back = new(0, 0, -1);
        var shape = new ObstacleShape([a, b, c, a, back, b, b, back, c, c, back, a]);
        var blocked = new PlayerObstacles();
        blocked.AddCameraBlocker(shape, new(0, 1, -3), Quaternion.Identity, Vector3.One);
        check("An object stops the camera one clearance before it",
            Near(Reach(blocked, null, 1, 0, 0, 1, 5), 3 - PlayerCameraTrace.Clearance));
        check("An object on the other side does not", Reach(blocked, null, 1, 0, 0, -1, 5) == 5);
        check("An object just past the eye still keeps its clearance",
            Near(Reach(blocked, null, 1, 0, 0, 1, 2.9), 3 - PlayerCameraTrace.Clearance));

        var room = new WorldRoomSolids();
        room.AddVisible(3, 1, 0, 2, 2, 4);
        check("A room's box stops the camera, and only in that room",
            Near(Reach(open, room, 1, 1, 0, 0, 5), 2 - PlayerCameraTrace.Clearance) && Reach(open, null, 1, 1, 0, 0, 5) == 5);
        room.AddVisible(0, 1, 5, 4, 2, 2);
        check("The nearest of object and box decides",
            Near(Reach(blocked, room, 1, 0, 0, 1, 6), 3 - PlayerCameraTrace.Clearance));
    }
}
