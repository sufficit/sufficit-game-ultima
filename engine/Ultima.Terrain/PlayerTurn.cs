namespace Ultima.Terrain;

/// <summary>Exponential yaw smoothing along the shorter arc. Angles are radians, rate is per second.</summary>
internal static class PlayerTurn
{
    // Rate at which the player's body follows the travel heading outside a pivot.
    internal const double BodyRate = 16;

    internal static double TravelLean(double previousX, double previousZ, double x, double z, double delta)
    {
        var pace = Math.Min(double.Hypot(previousX, previousZ), double.Hypot(x, z));
        if (pace < .4 || delta <= 0) return 0;
        var heading = Math.Atan2(previousZ * x - previousX * z, previousX * x + previousZ * z);
        var lean = Math.Atan(pace * heading / (delta * PlayerSegmentMass.Gravity));
        // Stepping supplies most of the balance during the short keyboard turns.
        return Math.Clamp(lean * .28, -.085, .085);
    }

    internal static double Toward(double current, double target, double delta, double rate)
    {
        var difference = Math.IEEERemainder(target - current, Math.Tau);
        return current + difference * (1 - Math.Exp(-rate * Math.Max(0, delta)));
    }
}
