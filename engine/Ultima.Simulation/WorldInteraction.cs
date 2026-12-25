namespace Ultima.Terrain;

/// <summary>
/// Proximity and interaction rules: when the player counts as near a character, when the action
/// button makes the player inspect something, and what a collection click does.
/// </summary>
internal static class WorldInteraction
{
    /// <summary>Horizontal distance, in metres, within which the player can talk to an NPC.</summary>
    internal static double NearRadius => WorldRules.Current.TalkRadius;

    internal static string TooFar => WorldRules.Current.TooFar;
    internal static string AlreadyCollected => WorldRules.Current.AlreadyCollected;

    /// <summary>Whether (x, z) is within talking distance of (otherX, otherZ).</summary>
    internal static bool Near(double x, double z, double otherX, double otherZ) =>
        double.Hypot(x - otherX, z - otherZ) < NearRadius;

    /// <summary>
    /// Whether the action button plays the inspect action: a lantern in reach, or an object in reach while no NPC is
    /// near (talking takes precedence).
    /// </summary>
    internal static bool Inspects(bool frozen, bool lantern, bool nearNpc, bool objectNearby) =>
        !frozen && (lantern || (!nearNpc && objectNearby));

    /// <summary>
    /// The message that stops a collection click, or null when it may proceed: the point must be within reach and the
    /// resource not collected yet.
    /// </summary>
    internal static string? CollectionRefusal(bool reachable, bool collected) =>
        !reachable ? TooFar : collected ? AlreadyCollected : null;
}
