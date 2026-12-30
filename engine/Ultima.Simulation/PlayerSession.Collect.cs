namespace Ultima.Terrain;

// Collecting: what is within the player's reach, and whether a click digs, gathers or is refused.
internal sealed partial class PlayerSession
{
    /// <summary>Whether a point is within collecting distance of the middle of the body.</summary>
    internal static bool Reaches(PlayerSimulation body, WorldGround ground, double x, double y, double z) =>
        PlayerPose.CanCollect(x - body.X, y - body.HeightOnGround(ground) - PlayerCameraRig.BodyHeight / 2, z - body.Z);

    /// <summary>Whether the pointer may mark what a click would collect: only in collect mode, with the player free.</summary>
    internal static bool Previews(PlayerSimulation body, string? mode) => mode == "collect" && !body.Frozen;

    /// <summary>How much larger the mark is than the object it covers, so the two do not overlap.</summary>
    internal const double MarkScale = 1.03;

    /// <summary>How far above the ground the ring that marks reachable soil lies, in metres.</summary>
    internal const double MarkLift = .04;

    /// <summary>Whether a click at a point would be accepted, by the same rule that refuses it.</summary>
    internal static bool Collectable(PlayerSimulation body, WorldGround ground, double x, double y, double z, bool collected) =>
        WorldInteraction.CollectionRefusal(Reaches(body, ground, x, y, z), collected) is null;

    /// <summary>
    /// Starts the action ("dig" or "gather") that collects at a point, replacing one still playing. Refusal is the
    /// message for the player; a frozen player, or one with an object in hand, does nothing and gets no message.
    /// </summary>
    internal (bool Started, string? Refusal) Collect(PlayerSimulation body, WorldGround ground, string action,
        double x, double y, double z, bool collected, bool holding, bool dressed)
    {
        if (body.Frozen || holding) return (false, null);
        if (WorldInteraction.CollectionRefusal(Reaches(body, ground, x, y, z), collected) is { } refusal) return (false, refusal);
        if (BeginAction(action, null, dressed) is not { } clip) return (false, null);
        Action.Begin(clip, x, z);
        return (true, null);
    }
}
