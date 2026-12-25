namespace Ultima.Terrain;

/// <summary>
/// Everything one game gives the engine: its items, distances and messages, fixed characters and scattered scenery.
/// </summary>
internal sealed record WorldContent(WorldItemCatalog Items, WorldRules Rules, WorldCast Cast, WorldScenery Scenery)
{
    /// <summary>
    /// The content the engine reads. This default is the engine's only reference to the garden: it goes away when the
    /// game becomes a project of its own.
    /// </summary>
    internal static WorldContent Current { get; private set; } = WorldGardenContent.Create();

    /// <summary>Supplies another game's content; call it at start, before a world is created.</summary>
    internal static void Use(WorldContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        Current = content;
    }
}
