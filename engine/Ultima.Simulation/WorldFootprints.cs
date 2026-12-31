namespace Ultima.Terrain;

/// <summary>
/// The boot prints on the ground: which place a new print takes, how much of each is left and who is near enough to
/// leave one. A fixed pool, reused oldest first; after construction it reserves no memory.
/// </summary>
/// <param name="capacity">Most prints at once.</param>
/// <param name="levels">Steps of opacity the view can draw.</param>
internal sealed class WorldFootprints(int capacity, int levels)
{
    /// <summary>Steps are followed within this distance of the player, on each axis.</summary>
    internal const double Reach = 10;
    private const double FadeStep = .07;
    private readonly double[] _opacity = new double[capacity], _left = new double[capacity];
    private double _moisture, _elapsed;
    private int _cursor;

    /// <summary>How many prints are still on the ground.</summary>
    internal int Visible
    {
        get
        {
            var count = 0;
            foreach (var left in _left) if (left > 0) count++;
            return count;
        }
    }

    /// <summary>Whether a body is near enough to the player for its steps to be followed.</summary>
    internal static bool Near(double x, double z, double playerX, double playerZ) =>
        !(Math.Abs(x - playerX) > Reach || Math.Abs(z - playerZ) > Reach);

    /// <summary>
    /// Whether a body's steps mark the ground, the grass and the shrubs: it is near the player and shown. The player's
    /// own body always counts, because the first-person view hides it.
    /// </summary>
    internal static bool Follows(bool shown, bool own, double x, double z, double playerX, double playerZ) =>
        (shown || own) && Near(x, z, playerX, playerZ);

    /// <summary>Adds a fresh print and returns the place it takes: a free one in turn, then the oldest.</summary>
    internal int Stamp(double opacity)
    {
        var slot = _cursor;
        _cursor = (_cursor + 1) % capacity;
        (_opacity[slot], _left[slot]) = (opacity, 1);
        return slot;
    }

    /// <summary>Fades the prints with the weather. Returns whether any level may have changed.</summary>
    internal bool Advance(double delta, double rain)
    {
        _elapsed += delta;
        if (_elapsed < FadeStep) return false;
        (_moisture, var fadePerSecond) = TerrainDirtTracks.AdvanceWeather(_moisture, rain, _elapsed);
        for (var i = 0; i < capacity; i++)
            if (_left[i] > 0) _left[i] = Math.Max(0, _left[i] - _elapsed * fadePerSecond);
        _elapsed = 0;
        return true;
    }

    /// <summary>Removes every print at once.</summary>
    internal void Clear() => Array.Clear(_left);

    /// <summary>The opacity step to draw, from 0 (faintest), or -1 when the print is gone.</summary>
    internal int Level(int slot) => _left[slot] > 0
        ? Math.Clamp((int)Math.Round(_opacity[slot] * Math.Sqrt(_left[slot]) * levels) - 1, 0, levels - 1) : -1;
}
