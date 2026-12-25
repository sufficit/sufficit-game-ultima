namespace Ultima.Terrain;

/// <summary>
/// The content of an authored room, such as the office. It shares the garden's items, rules, body models and scenery,
/// and states its own mechanics: nothing to carry, no guide and no companion.
/// </summary>
internal static class WorldRoomContent
{
    internal static WorldContent Create() =>
        WorldGardenContent.Create() with { Mechanics = new(Carry: false, Guide: false, Companion: false) };
}
