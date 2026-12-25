namespace Ultima.Terrain;

/// <summary>
/// The fixed characters one game gives the engine's open world: the body models of the player, the standing guide and
/// the patrolling companion (whose model remote players also wear), where the guide stands and the companion's patrol
/// is centred, in metres, and the dialogue names of the player and the companion. Any other speaker is the guide.
/// </summary>
internal sealed record WorldCast(string PlayerModel, string GuideModel, string CompanionModel, double GuideX, double GuideZ,
    double CompanionHomeX, double CompanionHomeZ, string PlayerSpeaker, string CompanionSpeaker)
{
    internal static WorldCast Current => WorldContent.Current.Cast;
}
