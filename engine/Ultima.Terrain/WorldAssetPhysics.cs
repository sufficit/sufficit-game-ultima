namespace Ultima.Terrain;

/// <summary>Weight and roots of loose objects and gatherable plants, from what each item declares.</summary>
internal static class WorldAssetPhysics
{
    internal static int Kind(string id) => WorldItemCatalog.Current.Find(id)?.CarryKind ?? 0;

    /// <summary>Estimated kilograms from the scaled local bounds in metres, before rotation.</summary>
    internal static double Mass(string id, double width, double height, double depth)
    {
        var volume = width * height * depth;
        if (width <= 0 || height <= 0 || depth <= 0 || !double.IsFinite(volume)
            || WorldItemCatalog.Current.Find(id) is not { } item) return 0;
        return volume * item.Density * item.Fill;
    }

    // Moist garden soil held together by the roots, in kg/m³.
    private const double RootSoilDensity = 1300;

    /// <summary>
    /// Clod of earth that comes out with an uprooted plant: horizontal radius and depth in metres,
    /// from the plant's scaled half extents and height. A plant pulled from the ground brings its
    /// roots and the soil they hold; it does not come out as clean stems.
    /// </summary>
    internal static (double Radius, double Depth) RootBall(double halfX, double halfZ, double height)
    {
        var radius = Math.Clamp(.34 * Math.Max(halfX, halfZ), .045, .20);
        return (radius, Math.Clamp(.55 * radius + .08 * height, .04, .16));
    }

    /// <summary>Kilograms of the root ball, taken as a half ellipsoid of soil.</summary>
    internal static double RootBallMass(double halfX, double halfZ, double height)
    {
        var (radius, depth) = RootBall(halfX, halfZ, height);
        return 2.0 / 3 * Math.PI * radius * radius * depth * RootSoilDensity;
    }

    // Turf closes bare soil from the edge: runners need about a week to root, then creep inward.
    private const double RegrowthLagDays = 7, RegrowthPerDay = .025 / 7;

    /// <summary>
    /// Radius in metres still bare after the given days where a plant was uprooted. The surrounding grass
    /// takes the patch back at roughly 2.5 cm a week, so a hand-wide hollow closes in about a month.
    /// </summary>
    internal static double BarePatchRadius(double radius, double days) => !(radius > 0) || !double.IsFinite(days) ? 0 :
        Math.Max(0, radius - RegrowthPerDay * Math.Max(0, days - RegrowthLagDays));

    internal static double Weight(double mass) => PlayerSegmentMass.Gravity * mass;
}
