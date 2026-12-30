namespace Ultima.Terrain;

/// <summary>
/// Chooses the one head close enough to the eye to be drawn hair by hair. It uses no renderer type.
/// </summary>
internal static class WorldHairDetail
{
    // The outer radius, in metres, avoids rebuilding the hair of a head that stays at the boundary.
    private const float Enter = 2.7f, Leave = 3.1f;

    // The head already detailed counts as a little closer, so two heads at the same distance do not alternate.
    private const float Kept = .90f;

    /// <summary>
    /// Whether a head at this squared distance replaces the best one so far, whose score it then updates.
    /// Start <paramref name="best"/> at positive infinity.
    /// </summary>
    internal static bool Prefers(float distanceSquared, bool detailed, ref float best)
    {
        var radius = detailed ? Leave : Enter;
        var score = detailed ? distanceSquared * Kept : distanceSquared;
        if (distanceSquared >= radius * radius || score >= best) return false;
        best = score;
        return true;
    }
}
