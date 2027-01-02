namespace Ultima.Terrain;

/// <summary>
/// The bent doubles drawn in place of touched shrubs (WorldShrubTouch). It keeps which copy each double stands for and
/// says when a double changes; one that stays with its copy is not told again.
/// </summary>
/// <param name="capacity">Doubles the view has.</param>
/// <param name="bend">Takes a scattered copy out of the plain draw, or puts it back.</param>
/// <param name="show">Shows or hides the double of a place.</param>
internal sealed class WorldShrubLayer(int capacity, Action<int, bool> bend, Action<int, bool> show)
{
    // The copy each double stands for on screen, or -1.
    private readonly int[] _drawn = [.. Enumerable.Repeat(-1, capacity)];

    /// <summary>Applies the shrubs bent now.</summary>
    internal void Show(WorldShrubTouch touch)
    {
        // Every copy left goes back first, so one that only changed places stays out of the plain draw.
        for (var slot = 0; slot < capacity; slot++)
            if (_drawn[slot] >= 0 && _drawn[slot] != touch.CopyAt(slot)) bend(_drawn[slot], false);
        for (var slot = 0; slot < capacity; slot++)
        {
            var copy = touch.CopyAt(slot);
            if (_drawn[slot] == copy) continue;
            if (copy >= 0) bend(copy, true);
            if (_drawn[slot] >= 0 != copy >= 0) show(slot, copy >= 0);
            _drawn[slot] = copy;
        }
    }
}
