namespace Ultima.Terrain;

/// <summary>Exponential yaw smoothing along the shorter arc. Angles are radians, rate is per second.</summary>
internal static class PlayerTurn
{
    // Rate at which the player's body follows the travel heading outside a pivot.
    internal const double BodyRate = 16;

    internal static double Toward(double current, double target, double delta, double rate)
    {
        var difference = Math.IEEERemainder(target - current, Math.Tau);
        return current + difference * (1 - Math.Exp(-rate * Math.Max(0, delta)));
    }
}
