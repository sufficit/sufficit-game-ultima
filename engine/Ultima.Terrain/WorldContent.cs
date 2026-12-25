namespace Ultima.Terrain;

/// <summary>
/// Everything one game gives the engine: its items, distances and messages, fixed characters and scattered scenery.
/// </summary>
internal sealed record WorldContent(WorldItemCatalog Items, WorldRules Rules, WorldCast Cast, WorldScenery Scenery)
{
    /// <summary>
    /// The content the engine reads. The engine has none of its own, so the game calls <see cref="Use"/> first.
    /// </summary>
    internal static WorldContent Current => current ??
        throw new InvalidOperationException("No game content. Call WorldContent.Use before reading the world.");

    private static WorldContent? current;

    /// <summary>Supplies another game's content; call it at start, before a world is created.</summary>
    internal static void Use(WorldContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        current = content;
    }
}
