namespace Ultima.Terrain;

/// <summary>
/// Which layers of ground cover advance in a frame, and in what order. They all progress, but a frame builds one tile at most.
/// </summary>
/// <param name="advance">Advances one layer (Near, Lawn or Far) and says whether it built a tile.</param>
internal sealed class WorldCoverTurns(Func<int, bool> advance)
{
    internal const int Near = 0, Lawn = 1, Far = 2;

    /// <summary>Advances the layers until one builds. Without a planted lawn, only the near and the far grass take turns.</summary>
    internal void Advance(int frame, bool hasLawn)
    {
        var lawnFirst = WorldCoverRing.LawnFirst(frame);
        if (hasLawn && lawnFirst && advance(Lawn)) return;
        if (advance(Near)) return;
        if (hasLawn && !lawnFirst && advance(Lawn)) return;
        advance(Far);
    }
}
