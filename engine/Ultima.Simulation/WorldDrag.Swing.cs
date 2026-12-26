namespace Ultima.Terrain;

internal static partial class WorldDrag
{
    // Squared radius of gyration of an evenly loaded footprint: how hard the load is to turn against how hard it is to slide.
    private static double Gyration(double halfX, double halfZ) => (halfX * halfX + halfZ * halfZ) / 3;

    /// <summary>
    /// Radians the load turns per metre the hands advance. The lever goes from the centre of weight to the hands: a push
    /// whose line crosses that centre turns nothing, and one at an end moves that end while the other holds back.
    /// </summary>
    internal static double TurnRate(Point lever, Point direction, double halfX, double halfZ) =>
        (lever.Z * direction.X - lever.X * direction.Z) /
        (Gyration(halfX, halfZ) + lever.X * lever.X + lever.Z * lever.Z);

    /// <summary>Share of the load's friction the hands must overcome: 1 through the centre of weight, less towards an end.</summary>
    internal static double WeightShare(Point lever, Point direction, double halfX, double halfZ)
    {
        var arm = lever.Z * direction.X - lever.X * direction.Z;
        var gyration = Gyration(halfX, halfZ);
        return Math.Sqrt(gyration / (gyration + arm * arm));
    }

    /// <summary>One free step of the hands: they keep their point of the load, which turns around its own weight.</summary>
    internal static Impact Swing(Point center, Point player, Point grip, Point step, double halfX, double halfZ)
    {
        var turn = Math.Clamp(TurnRate(grip - center, step, halfX, halfZ), -.08, .08);
        var next = grip + step;
        return new(grip, next + (center - grip).Rotate(turn), next + (player - grip).Rotate(turn), turn, false);
    }
}
