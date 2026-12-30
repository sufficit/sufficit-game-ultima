namespace Ultima.Terrain;

/// <summary>The painted water of the map: which surfaces exist, how high they stand and where they flow.</summary>
internal sealed class WorldWaters
{
    /// <summary>Height above the ground of a water paint that has none of its own.</summary>
    internal const double Lift = .12;

    private readonly Dictionary<string, WorldWater> _all = new(StringComparer.Ordinal);

    /// <summary>The surfaces by resource id.</summary>
    internal IReadOnlyDictionary<string, WorldWater> All => _all;

    /// <summary>Follows the water paints still in the world and the ground under them.</summary>
    internal void Sync(IEnumerable<WorldEditOp> paints, TerrainSurface surface, Func<double, double, double> ground)
    {
        _all.Clear();
        foreach (var op in paints)
        {
            if (!double.IsFinite(op.X + op.Z + op.R) || op.R <= 0) continue;
            var id = op.ResourceId("water");
            // An excavated pond carries its own height above the ground.
            var level = ground(op.X, op.Z) + (double.IsFinite(op.Dh) ? op.Dh : Lift);
            var (east, north) = WorldWaterFlow.At(surface, op.X, op.Z, op.R);
            _all[id] = new(id, op, level, east, north);
        }
    }

    /// <summary>Where something light comes to rest: on the highest water over this point, or on the ground.</summary>
    internal double Float(double x, double z, double ground)
    {
        foreach (var water in _all.Values)
            if (double.Hypot(x - water.Op.X, z - water.Op.Z) < water.Op.R) ground = Math.Max(ground, water.Level);
        return ground;
    }
}
