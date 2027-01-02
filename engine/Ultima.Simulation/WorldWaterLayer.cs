namespace Ultima.Terrain;

/// <summary>
/// The painted waters shown on the map. It keeps what the view drew for each one and decides which to draw, move or
/// drop; the view only draws, places and removes them.
/// </summary>
/// <param name="draw">Draws a water that is new on the map.</param>
/// <param name="place">Puts what the view drew where the water stands now.</param>
/// <param name="drop">Removes what the view drew for a water that left the map.</param>
internal sealed class WorldWaterLayer<T>(Func<WorldWater, T> draw, Action<T, WorldWater> place, Action<T> drop) where T : class
{
    private readonly WorldWaters _waters = new();
    private readonly Dictionary<string, T> _byId = new(StringComparer.Ordinal);

    /// <summary>What the view drew, with the water it stands for. Change it only through the layer.</summary>
    internal Dictionary<T, WorldWater> Drawn { get; } = [];

    /// <summary>The water this drawing stands for, or null when it is no water.</summary>
    internal WorldWater? Of(T drawn) => Drawn.GetValueOrDefault(drawn);

    /// <summary>Follows the water paints still in the world and the ground under them.</summary>
    internal void Sync(IEnumerable<WorldEditOp> paints, TerrainSurface surface, Func<double, double, double> ground)
    {
        _waters.Sync(paints, surface, ground);
        foreach (var (id, drawn) in _byId)
        {
            if (_waters.All.ContainsKey(id)) continue;
            Drawn.Remove(drawn);
            drop(drawn);
            // Removing entries keeps a dictionary's enumeration valid.
            _byId.Remove(id);
        }
        foreach (var (id, water) in _waters.All)
        {
            if (!_byId.TryGetValue(id, out var drawn)) drawn = _byId[id] = draw(water);
            place(drawn, water);
            Drawn[drawn] = water;
        }
    }

    /// <summary>Where something light comes to rest: on the highest water over this point, or on the ground.</summary>
    internal double Float(double x, double z, double ground) => _waters.Float(x, z, ground);
}
