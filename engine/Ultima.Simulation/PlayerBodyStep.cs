namespace Ultima.Terrain;

/// <summary>
/// What the player's body needs from outside the simulation to solve one frame: the gait clock the view keeps for
/// this body, the conversation partner and the running action. Engine (left-handed) coordinates; NaN means none.
/// </summary>
internal readonly record struct PlayerBodyStep(
    double Phase, double Weight, double Clock, double Speech, int NameLength,
    double PartnerX, double PartnerZ,
    double ActionX, double ActionZ, double ActionElapsed, double ActionDuration, double ActionBend, double ActionReach)
{
    /// <summary>The player is in a conversation and turns to the partner.</summary>
    internal bool Listening => double.IsFinite(PartnerX);
}
