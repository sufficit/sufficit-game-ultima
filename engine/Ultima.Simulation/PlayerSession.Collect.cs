namespace Ultima.Terrain;

// Collecting: what is within the player's reach, and whether a click digs, gathers or is refused.
internal sealed partial class PlayerSession
{
    /// <summary>Whether a point is within collecting distance of the middle of the body.</summary>
    internal static bool Reaches(PlayerSimulation body, WorldGround ground, double x, double y, double z) =>
        PlayerPose.CanCollect(x - body.X, y - body.HeightOnGround(ground) - PlayerCameraRig.BodyHeight / 2, z - body.Z);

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
