namespace Ultima.Terrain;

/// <summary>
/// Distances, in metres, and texts one game gives the engine's interaction and map rules: how close the player must be
/// to talk, how far a lantern can be switched (horizontally and in height), how far the open-world map reaches, and
/// the messages that refuse a collection click.
/// </summary>
internal sealed record WorldRules(double TalkRadius, double LanternReach, double LanternReachHeight, double MapRange,
    string TooFar, string AlreadyCollected)
{
    // The engine's only reference to the garden's rules: it goes away when the game becomes a project of its own.
    internal static WorldRules Current { get; } = WorldGardenRules.Create();
}
