namespace Ultima.Terrain;

/// <summary>
/// When the shoes of the bodies are looked at again for prints, dust and pressed grass: 20 times a second at most,
/// whatever the frame rate. It reserves no memory.
/// </summary>
internal sealed class WorldStepClock
{
    /// <summary>The shortest time between two looks, in seconds.</summary>
    internal const double Interval = .05;

    private double _elapsed;

    /// <summary>Adds a frame. Returns the seconds since the last look when another one is due, otherwise 0.</summary>
    internal double Advance(double delta)
    {
        _elapsed += delta;
        if (_elapsed < Interval) return 0;
        var elapsed = _elapsed;
        _elapsed = 0;
        return elapsed;
    }
}
