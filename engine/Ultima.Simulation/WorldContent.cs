namespace Ultima.Terrain;

/// <summary>
/// Everything one situation gives the engine: its items, distances and messages, fixed characters, scattered scenery
/// and optional mechanics.
/// </summary>
public sealed record WorldContent(WorldItemCatalog Items, WorldRules Rules, WorldCast Cast, WorldScenery Scenery,
    WorldMechanics Mechanics)
{
    /// <summary>
    /// The content the engine reads. The engine has none of its own, so the game calls <see cref="Use"/> first.
    /// </summary>
    internal static WorldContent Current => current ??
        throw new InvalidOperationException("No game content. Call WorldContent.Use before reading the world.");

    private static WorldContent? current;

    /// <summary>Supplies a situation's content; call it at start, before its scene is created.</summary>
    public static void Use(WorldContent content)
    {
        ArgumentNullException.ThrowIfNull(content);
        current = content;
    }
}
