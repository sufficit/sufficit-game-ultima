namespace Ultima.Terrain;

/// <summary>An open conversation between two characters, by their places in the roster.</summary>
internal readonly record struct WorldCastExchange(int From, int To, string Title);
