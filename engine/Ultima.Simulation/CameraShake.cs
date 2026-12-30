namespace Ultima.Terrain;

/// <summary>
/// Trauma-based camera shake: hits add trauma, which always decays to rest. The shake is its square, so light touches barely
/// move the view. It only offsets the drawn camera; the player's aim and movement never see it.
/// </summary>
internal sealed class CameraShake
{
    private const double Decay = 1.6;
    // Share of the camera distance the view moves at full trauma: about 16 pixels on a 700 pixel high scene.
    private const double Reach = .02;
    private double _clock;

    internal double Trauma { get; private set; }

    /// <summary>Offsets along the view's right and up, -1 to 1.</summary>
    internal double Right { get; private set; }
    internal double Up { get; private set; }

    internal void Add(double trauma) => Trauma = Math.Clamp(Trauma + trauma, 0, 1);

    internal void Advance(double delta)
    {
        if (Trauma <= 0) return;
        Trauma = Math.Max(0, Trauma - Decay * delta);
        _clock += delta * 30;
        var shake = Trauma * Trauma;
        // Sines at unrelated rates: smooth, never a random buzz.
        (Right, Up) = (shake * Math.Sin(_clock * 1.7), shake * Math.Sin(_clock * 2.3));
    }

    /// <summary>
    /// Metres the view moves along its right and up, for a camera this far from its target; the vertical part is gentler.
    /// </summary>
    internal (double Right, double Up) Offset(double distance)
    {
        if (Trauma <= 0) return default;
        var reach = Reach * Math.Clamp(distance, 1, 12);
        return (Right * reach, Up * reach * .7);
    }

    /// <summary>
    /// The same offset in world axes, for a view orbiting at this angle around Y (from +X towards +Z).
    /// </summary>
    internal (double X, double Y, double Z) Shift(double alpha, double distance)
    {
        var (right, up) = Offset(distance);
        return (-Math.Sin(alpha) * right, up, Math.Cos(alpha) * right);
    }

    internal void Rest() => Trauma = Right = Up = 0;
}
