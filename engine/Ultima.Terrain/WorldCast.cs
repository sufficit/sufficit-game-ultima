namespace Ultima.Terrain;

/// <summary>
/// The fixed characters one game gives the engine's open world: the body models of the player, the standing guide and
/// the patrolling companion (whose model remote players also wear), where the guide stands and the companion's patrol
/// is centred, in metres, and the dialogue names of the player and the companion. Any other speaker is the guide.
/// </summary>
internal sealed record WorldCast(string PlayerModel, string GuideModel, string CompanionModel, double GuideX, double GuideZ,
    double CompanionHomeX, double CompanionHomeZ, string PlayerSpeaker, string CompanionSpeaker)
{
    // The engine's only reference to the garden's cast: it goes away when the game becomes a project of its own.
    internal static WorldCast Current { get; } = WorldGardenCast.Create();
}
