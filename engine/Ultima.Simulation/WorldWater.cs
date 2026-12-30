namespace Ultima.Terrain;

/// <summary>One painted water surface: its brush, its height and its current in metres per second.</summary>
internal sealed record WorldWater(string Id, WorldEditOp Op, double Level, double East, double North)
{
    /// <summary>Metres after which the ripples repeat.</summary>
    internal const double RipplePeriod = 3;

    /// <summary>Whether the water stands still.</summary>
    internal bool Still => East == 0 && North == 0;

    /// <summary>How many times the ripples repeat across the surface.</summary>
    internal double RippleRepeat => 2 * Op.R / RipplePeriod;

    /// <summary>Where the ripples are sampled after this time, in repeats: the window moves against the current.</summary>
    internal (double East, double North) Drift(double east, double north, double delta) =>
        ((east - East * delta / RipplePeriod) % 1, (north - North * delta / RipplePeriod) % 1);
}
