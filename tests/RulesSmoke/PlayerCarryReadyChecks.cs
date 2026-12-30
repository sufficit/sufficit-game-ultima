using Ultima.Terrain;

// When the carry button works, without a view.
internal static class PlayerCarryReadyChecks
{
    internal static void Run(Action<string, bool> check, WorldGround ground)
    {
        PlayerSession player = new();
        PlayerSimulation body = new() { X = 3, Z = 4, Feet = 10 };
        check("A free player may use the carry button", player.CarryReady(body, "off"));
        check("A selected build tool keeps the carry button idle",
            !player.CarryReady(body, "collect") && !player.CarryReady(body, "remove") && !player.CarryReady(body, null));

        body.Frozen = true;
        check("A frozen player carries nothing", !player.CarryReady(body, "off"));
        body.Frozen = false;

        var garden = WorldContent.Current;
        try
        {
            WorldContent.Use(WorldRoomContent.Create());
            check("A situation without carrying keeps the button idle", !player.CarryReady(body, "off"));
        }
        finally { WorldContent.Use(garden); }
        check("The button works again where objects can be carried", player.CarryReady(body, "off"));

        var middle = 10 + PlayerCameraRig.BodyHeight / 2;
        var started = player.Collect(body, ground, "dig", 4, middle, 5, false, false, false) == (true, null);
        check("The button waits while an action plays", started && !player.CarryReady(body, "off"));
    }
}
