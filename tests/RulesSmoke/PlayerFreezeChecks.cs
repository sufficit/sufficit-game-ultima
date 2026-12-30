using Ultima.Terrain;

// Holding the player still during a conversation or a window, without a view.
internal static class PlayerFreezeChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround(authored: true);
        var player = new PlayerSession();
        var body = new PlayerSimulation();
        var talk = new WorldTalk();
        var keys = new double[7];
        void Walk()
        {
            double x = 0, z = 0, yaw = 0;
            for (var i = 0; i < 30; i++)
                (x, z, yaw, _) = player.Movement.Advance(x, 0, z, yaw, 0, 1, 0, 1, 0, 0, false, 1 / 60d,
                    ground.Surface, ground.Volumes, false);
        }

        Walk();
        var walked = player.Movement.Speed > 0;
        player.SetKey("KeyW", true);
        player.Input.SetGamepad(1, 0, 0, 0, 0, 0);
        player.Freeze(body, talk, "[true,\"someone else\"]");
        player.Input.Read(keys);
        check("A conversation freezes the player and stops the walk", walked && body.Frozen && player.Movement.Speed == 0);
        check("The speaker of the conversation becomes the partner", talk.Partner == WorldTalk.Guide);
        check("Freezing releases the keys and keeps the gamepad", keys[1] == 0 && keys[2] > 0);

        player.Freeze(body, talk, "[true]");
        check("A window without a speaker freezes the player and leaves no partner", body.Frozen && talk.Partner is null);

        player.Freeze(body, talk, "[true,\"someone else\"]");
        player.SetKey("KeyD", true);
        player.Freeze(body, talk, "[false,\"someone else\"]");
        player.Input.Read(keys);
        check("Closing the conversation frees the player and leaves no partner", !body.Frozen && talk.Partner is null);
        check("Freeing the player keeps the keys already held", keys[0] == 1);

        player.Freeze(body, talk, "[true]");
        player.Freeze(body, talk, "{}");
        check("A message that is not a list frees the player", !body.Frozen);
    }
}
