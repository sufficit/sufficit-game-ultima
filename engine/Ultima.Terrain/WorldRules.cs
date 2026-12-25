namespace Ultima.Terrain;

/// <summary>
/// Distances, in metres, and texts one game gives the engine's interaction and map rules: how close the player must be
/// to talk, how far a lantern can be switched (horizontally and in height), how far the open-world map reaches, and
/// the messages that refuse a collection click.
/// </summary>
internal sealed record WorldRules(double TalkRadius, double LanternReach, double LanternReachHeight, double MapRange,
    string TooFar, string AlreadyCollected)
{
    internal static WorldRules Current => WorldContent.Current.Rules;
}
