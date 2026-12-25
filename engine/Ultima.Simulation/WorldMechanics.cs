namespace Ultima.Terrain;

/// <summary>
/// The optional mechanics one situation turns on: carrying loose objects, the standing guide and the patrolling
/// companion. What every situation shares (walking, camera, collision, network) is not listed here.
/// </summary>
public sealed record WorldMechanics(bool Carry, bool Guide, bool Companion)
{
    internal static WorldMechanics Current => WorldContent.Current.Mechanics;
}
