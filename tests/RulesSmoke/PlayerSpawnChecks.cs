using Ultima.Terrain;

// Where the player is put back is decided with no scene, page or graphics card.
internal static class PlayerSpawnChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround(authored: true);
        var player = new PlayerSession();
        player.Configure(PlayerSession.DefaultBody, ground.Surface);

        check("A saved pose is read with its place and facing",
            player.ReadSpawn("""{"x":3,"z":-4,"ry":1.5}""", ground, room: false) is (3, -4, 1.5));
        check("A saved pose without a facing or with a text is refused",
            player.ReadSpawn("""{"x":3,"z":-4}""", ground, room: false) is null &&
            player.ReadSpawn("""{"x":"3","z":-4,"ry":0}""", ground, room: false) is null);

        player.ConfigureAuthoredScene(new WorldSceneCast(), [-4, 4, -4, 4], [1, 2, 0, 2, 1, 2], 5, 0);
        check("A free place of a room is accepted", player.ReadSpawn("""{"x":-2,"z":-2,"ry":0}""", ground, room: true) is (-2, -2, 0));
        check("A place outside the room or inside a solid is refused",
            player.ReadSpawn("""{"x":50,"z":0,"ry":0}""", ground, room: true) is null &&
            player.ReadSpawn("""{"x":1.5,"z":1.5,"ry":0}""", ground, room: true) is null);

        var body = new PlayerSimulation { JumpHeight = .7 };
        player.PlaceBody(body, -2, -1, .5);
        check("A player put back stands still on the ground, at the place and facing asked",
            body.X == -2 && body.Z == -1 && body.Yaw == .5 && body.JumpHeight == 0 && player.Movement.Speed == 0);
        check("The camera starts behind the player",
            PlayerCameraRig.Behind(0) == PlayerCameraRig.DefaultAlpha && PlayerCameraRig.Behind(.5) == -Math.PI / 2 - .5);
    }
}
