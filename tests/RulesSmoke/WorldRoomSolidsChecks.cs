using Ultima.Terrain;

// What stops the player and the camera in a room is decided with no scene, page or graphics card.
internal static class WorldRoomSolidsChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var room = new WorldRoomSolids();
        check("An empty room does not shorten the camera", room.CameraReach(0, 1, 0, 1, 0, 0, 5) == 5);

        room.AddVisible(4, 1, 0, 2, 2, 4);
        room.AddInvisible(-3, 1, 0, 2, 2, 2);
        check("A room lists each box by its limits, the drawn ones first",
            room.Visible == 1 && room.Bounds.SequenceEqual([3, 5, 0, 2, -2, 2, -4, -2, 0, 2, -1, 1]));
        check("The camera stops one clearance before a drawn box",
            Math.Abs(room.CameraReach(0, 1, 0, 1, 0, 0, 5) - (3 - PlayerCameraTrace.Clearance)) < 1e-9);
        check("An invisible box does not stop the camera", room.CameraReach(0, 1, 0, -1, 0, 0, 5) == 5);
        check("A box beyond the camera or beside the ray does not shorten it",
            room.CameraReach(0, 1, 0, 1, 0, 0, 2) == 2 && room.CameraReach(0, 3, 0, 1, 0, 0, 5) == 5);
        check("A box against the target leaves the shortest distance",
            room.CameraReach(2.9, 1, 0, 1, 0, 0, 5) == PlayerCameraTrace.MinimumDistance);
        check("A box that holds the target does not count", room.CameraReach(4, 1, 0, 1, 0, 0, 5) == 5);

        var refused = false;
        try { room.AddVisible(0, 0, 0, 1, 1, 1); }
        catch (InvalidOperationException) { refused = true; }
        check("A drawn box after an invisible one is refused", refused && room.Visible == 1);
    }
}
