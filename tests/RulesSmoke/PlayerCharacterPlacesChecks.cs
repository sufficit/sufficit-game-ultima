using Ultima.Terrain;

// Which characters stand in the player's way is decided with no scene, page or graphics card.
internal static class PlayerCharacterPlacesChecks
{
    internal static void Run(Action<string, bool> check)
    {
        var ground = new WorldGround(authored: true);
        var player = new PlayerSession();
        var companion = new WorldCompanion();
        var body = new PlayerSimulation();
        bool Blocked(double x, double y, double z) =>
            player.Characters.Move(PlayerCharacterSpace.Player, x - 1, y, z, x, z).Blocked;

        var guideY = player.PlaceCharacters(body, companion, ground);
        check("The guide's height is the ground's at the guide's place", guideY == WorldGuide.Height(ground));
        check("Placing the characters stands the companion on the ground",
            companion.Y == ground.Surface.Height(companion.X, companion.Z) + PlayerSimulation.StandGap);
        check("The guide blocks the player", Blocked(WorldGuide.X, guideY, WorldGuide.Z));
        check("The companion blocks the player", Blocked(companion.X, companion.Y, companion.Z));

        var garden = WorldContent.Current;
        try
        {
            WorldContent.Use(WorldRoomContent.Create());
            player.PlaceCharacters(body, companion, ground);
            check("Characters a situation does not have never block the player",
                !Blocked(WorldGuide.X, guideY, WorldGuide.Z) && !Blocked(companion.X, companion.Y, companion.Z));
        }
        finally { WorldContent.Use(garden); }
        player.PlaceCharacters(body, companion, ground);
        check("The characters block again where the situation has them",
            Blocked(WorldGuide.X, guideY, WorldGuide.Z) && Blocked(companion.X, companion.Y, companion.Z));
    }
}
