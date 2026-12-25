namespace Ultima.Terrain;

/// <summary>
/// Settings of each scatter the renderer runs through <see cref="TerrainScatter"/>: the seed every client derives from
/// the same id, the attempt budget and the placement limits. Those of pines, loose stones and workshop items are
/// content of the game (<see cref="WorldScenery"/>).
/// </summary>
internal static class TerrainScatterPlan
{
    internal const int PlanSize = 11;
    internal const int Seed = 0, Total = 1, Budget = 2, MinRadius = 3, MaxAltitude = 4, MaxSlope = 5, MinScale = 6,
        MaxScale = 7, Sink = 8, Tree = 9, Workshop = 10;

    /// <summary>Attempts per requested instance; pines get a fixed budget.</summary>
    internal const int AttemptsPerInstance = 40;

    /// <summary>Loose stones use the source rock mesh scaled to a hand-sized span in metres.</summary>
    internal static void LooseStones(Span<double> plan, string seedId, double prototypeSize)
    {
        var stones = WorldSceneryPlan.Limits.LooseStones;
        Fill(plan, "instances", seedId, stones.Count, stones.MinRadius, stones.MaxAltitude, stones.MaxSlope,
            stones.MinScale / prototypeSize, stones.MaxScale / prototypeSize, stones.Sink);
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
                var pines = WorldSceneryPlan.Limits.Pines;
                plan[Tree] = 1;
                Set(plan, count, WorldSceneryPlan.Limits.PineAttempts, pines.MinRadius, pines.MaxAltitude, pines.MaxSlope,
                    pines.MinScale, pines.MaxScale, Or(sink, pines.Sink));
                break;
            case "workshop":
                var shop = WorldSceneryPlan.Limits.Workshop;
                plan[Workshop] = 1;
                var items = Set(count, shop.Count);
                Set(plan, items, Math.Ceiling(items * AttemptsPerInstance), shop.MinRadius, shop.MaxAltitude,
                    shop.MaxSlope, Set(minScale, shop.MinScale), Set(maxScale, shop.MaxScale), Or(sink, shop.Sink));
                break;
            default:
                var low = Or(minScale, 1);
                Set(plan, count, Math.Ceiling(count * AttemptsPerInstance), Set(minRadius, 5), Or(maxAltitude,
                    double.PositiveInfinity),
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
