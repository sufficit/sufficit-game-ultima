namespace Ultima.Terrain;

/// <summary>Who is in an authored scene after a roster was applied, in roster order.</summary>
/// <param name="Serials">The serial of each character.</param>
/// <param name="Seats">The place of each character.</param>
/// <param name="Host">The index of whoever is at the counter, or -1.</param>
internal readonly record struct WorldCastArrangement(int[] Serials, WorldCastSeat[] Seats, int Host);
