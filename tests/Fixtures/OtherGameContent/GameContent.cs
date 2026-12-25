namespace Ultima.Terrain;

/// <summary>The smallest content a game can hand to the engine: one item and nothing scattered.</summary>
public static class GameContent
{
    public static WorldContent Create()
    {
        var none = new WorldScatterLimits(Count: 0, MinRadius: 0, MaxAltitude: 0, MaxSlope: 0, MinScale: 1, MaxScale: 1, Sink: 0);
        return new(
            new WorldItemCatalog(new WorldItem("office.chair") { Name = "Chair", Blocking = WorldItemBlocking.Always }),
            new WorldRules(TalkRadius: 2, LanternReach: 0, LanternReachHeight: 0, MapRange: 20, TooFar: "Too far.", AlreadyCollected: "Gone."),
            new WorldCast(PlayerModel: "character.villager", GuideModel: "character.guardian", CompanionModel: "character.wanderer",
                GuideX: 0, GuideZ: 0, CompanionHomeX: 0, CompanionHomeZ: 0, PlayerSpeaker: "You", CompanionSpeaker: "Colleague"),
            new WorldScenery([], [], none, PineAttempts: 0, LooseStones: none, Workshop: none));
    }
}
