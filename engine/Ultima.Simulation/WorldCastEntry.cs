namespace Ultima.Terrain;

/// <summary>What the outside data says about a character's place. A spot or desk below zero was not given.</summary>
internal readonly record struct WorldCastEntry(string? Station, string? State, int Spot = -1, int Desk = -1);
