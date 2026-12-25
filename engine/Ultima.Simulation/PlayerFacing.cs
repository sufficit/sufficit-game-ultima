namespace Ultima.Terrain;

/// <summary>
/// Where a character turns while it is not steering: towards its dialogue partner while listening, and towards the
/// point of an action (gathering, digging) once it has nearly stopped.
/// </summary>
internal static class PlayerFacing
{
    /// <summary>Turn rate towards the dialogue partner, per second.</summary>
    internal const double ListenRate = 7;
    /// <summary>Turn rate towards an action point, per second.</summary>
    internal const double ActionRate = 13;
    /// <summary>A character slower than this, in metres per second, faces its action point.</summary>
    internal const double StillPace = .4;

    /// <summary>
    /// The yaw after this frame's turns. Pass NaN coordinates for a partner or action point that does not apply.
    /// <paramref name="distance"/> is how far the character moved this frame.
    /// </summary>
    internal static double Yaw(double yaw, double x, double z, bool listening, double partnerX, double partnerZ,
        double actionX, double actionZ, double distance, double delta)
    {
        if (listening && double.IsFinite(partnerX))
            yaw = PlayerTurn.Toward(yaw, Math.Atan2(partnerX - x, partnerZ - z), delta, ListenRate);
        if (double.IsFinite(actionX) && (delta == 0 || distance < StillPace * delta))
            yaw = PlayerTurn.Toward(yaw, Math.Atan2(actionX - x, actionZ - z), delta, ActionRate);
        return yaw;
    }
}
