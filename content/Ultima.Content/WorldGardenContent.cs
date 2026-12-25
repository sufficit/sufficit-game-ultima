namespace Ultima.Terrain;

/// <summary>Ultima's garden as one piece of content (content of the game, not of the engine).</summary>
internal static class WorldGardenContent
{
    internal static WorldContent Create() =>
        new(WorldGardenItems.Create(), WorldGardenRules.Create(), WorldGardenCast.Create(), WorldGardenScenery.Create(),
            new WorldMechanics(Carry: true, Guide: true, Companion: true));
}
