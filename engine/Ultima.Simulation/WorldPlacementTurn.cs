namespace Ultima.Terrain;

/// <summary>
/// One map being placed. The first map fills an empty garden object by object; a later one, not
/// <paramref name="Filling"/>, replaces the whole set at once, without a gap.
/// </summary>
internal readonly record struct WorldPlacementTurn(int Revision, bool Filling);
