namespace Ultima.Terrain;

/// <summary>
/// Settings of each scatter the renderer runs through <see cref="TerrainScatter"/>: the seed every client derives from
/// the same id, the attempt budget and the placement limits of pines, workshop items and generic instances.
/// </summary>
internal static class TerrainScatterPlan
{
    internal const int PlanSize = 11;
    internal const int Seed = 0, Total = 1, Budget = 2, MinRadius = 3, MaxAltitude = 4, MaxSlope = 5, MinScale = 6,
        MaxScale = 7, Sink = 8, Tree = 9, Workshop = 10;

    /// <summary>Attempts per requested instance; pines get a fixed budget.</summary>
    internal const int AttemptsPerInstance = 40, PineAttempts = 2400;

    /// <summary>Loose stones use the source rock mesh scaled to a hand-sized span in metres.</summary>
    internal static void LooseStones(Span<double> plan, string seedId, double prototypeSize)
    {
        Fill(plan, "instances", seedId, 20, 5, 12, .55, .20 / prototypeSize, .35 / prototypeSize, 0);
    }

    /// <summary>32-bit FNV-1a over the UTF-16 code units of <paramref name="id"/>, as every client computes it.</summary>
    internal static uint SeedOf(string id)
    {
        var hash = 2166136261u;
        foreach (var unit in id)
        {
            hash ^= unit;
            hash *= 16777619u;
        }
        return hash;
    }

    /// <summary>
    /// Fills <paramref name="plan"/> for a scatter of <paramref name="kind"/> (<c>tree</c>, <c>workshop</c> or
    /// <c>instances</c>) seeded by <paramref name="seedId"/>. NaN, and zero where the client treated it as unset, takes
    /// the kind's default.
    /// </summary>
    internal static void Fill(Span<double> plan, string kind, string seedId, double count, double minRadius,
        double maxAltitude, double maxSlope, double minScale, double maxScale, double sink)
    {
        plan[Seed] = SeedOf(seedId);
        plan[Tree] = plan[Workshop] = 0;
        switch (kind)
        {
            case "tree":
                // Pines keep clear of the clearing and the summits, with a single scale.
                plan[Tree] = 1;
                Set(plan, count, PineAttempts, 6.5, 17, .5, .75, .75, Or(sink, 0));
                break;
            case "workshop":
                // Catalog items placed from the workshop: a few, mid-sized, slightly sunk.
                plan[Workshop] = 1;
                var items = Set(count, 3);
                Set(plan, items, Math.Ceiling(items * AttemptsPerInstance), 6, 16, .55, Set(minScale, .85),
                    Set(maxScale, 1.25), Or(sink, .02));
                break;
            default:
                var low = Or(minScale, 1);
                Set(plan, count, Math.Ceiling(count * AttemptsPerInstance), Set(minRadius, 5), Or(maxAltitude, double.PositiveInfinity),
                    Set(maxSlope, .6), low, Set(maxScale, low), Set(sink, 0));
                break;
        }
    }

    private static void Set(Span<double> plan, double count, double budget, double minRadius, double maxAltitude,
        double maxSlope, double minScale, double maxScale, double sink)
    {
        plan[Total] = Math.Ceiling(count);
        plan[Budget] = budget;
        plan[MinRadius] = minRadius;
        plan[MaxAltitude] = maxAltitude;
        plan[MaxSlope] = maxSlope;
        plan[MinScale] = minScale;
        plan[MaxScale] = maxScale;
        plan[Sink] = sink;
    }

    // Unset or zero takes the default, as `value || fallback` did.
    private static double Set(double value, double fallback) => double.IsNaN(value) || value == 0 ? fallback : value;

    // Only unset takes the default: zero is a valid value.
    private static double Or(double value, double fallback) => double.IsNaN(value) ? fallback : value;
}
