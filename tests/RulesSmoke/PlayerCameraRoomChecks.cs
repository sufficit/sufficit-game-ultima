using Ultima.Terrain;

/// <summary>Where the camera starts when a room opens.</summary>
internal static class PlayerCameraRoomChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var camera = new PlayerCameraRig { View = PlayerCameraView.FirstPerson };
        camera.EnterRoom(.4, 1.1, 6, null);
        check("A room without walking opens on its own view", camera.Alpha == .4 && camera.Beta == 1.1 && camera.Radius == 6);
        check("A room opens in the orbit view", camera.View == PlayerCameraView.Rear);
        camera.EnterRoom(.4, 1.1, 6, .5);
        check("A room with walking opens behind the player",
            camera.Alpha == PlayerCameraRig.Behind(.5) && camera.Beta == 1.1 && camera.Radius == 6);
        camera.EnterRoom(.4, 1.1, 6, 0);
        check("A player who faces straight ahead still has the camera behind", camera.Alpha == PlayerCameraRig.DefaultAlpha);
    }
}
