namespace Ultima.Terrain;

/// <summary>
/// Ultima's garden as one piece of content (content of the game, not of the engine). The engine's executable calls the
/// class of this name in whichever content project the build picks.
/// </summary>
public static class GameContent
{
    public static WorldContent Create() =>
        new(WorldGardenItems.Create(), WorldGardenRules.Create(), WorldGardenCast.Create(), WorldGardenScenery.Create());
}
