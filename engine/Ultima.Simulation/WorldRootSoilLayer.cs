using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The earth of uprooted plants shown: the bare soil each one left and the clod that travels with it. It keeps what the
/// view drew for each plant and decides which to draw, resize, move or drop; the view only does so.
/// </summary>
/// <param name="drawHollow">Draws the bare soil at its place; its size comes next.</param>
/// <param name="drawClod">Draws a clod with these half sizes; its place comes next.</param>
/// <param name="regrow">Shows the bare soil with this radius in metres, or hides it at zero.</param>
/// <param name="place">Puts a clod's centre at a point in engine axes, shown or hidden.</param>
/// <param name="drop">Removes what the view drew.</param>
internal sealed class WorldRootSoilLayer<T>(Func<WorldRootHollow, T> drawHollow, Func<Vector3, T> drawClod,
    Action<T, float> regrow, Action<T, Vector3, bool> place, Action<T> drop) where T : class
{
    private readonly Dictionary<string, T> _hollows = new(StringComparer.Ordinal);
    private readonly Dictionary<string, T> _clods = new(StringComparer.Ordinal);

    /// <summary>Where uprooted plants left bare soil.</summary>
    internal WorldRootHollows Hollows { get; } = new();

    /// <summary>What the view drew for each plant's bare soil, by resource id.</summary>
    internal IReadOnlyDictionary<string, T> DrawnHollows => _hollows;

    /// <summary>What the view drew for each plant's clod, by resource id.</summary>
    internal IReadOnlyDictionary<string, T> DrawnClods => _clods;

    /// <summary>Draws the bare soil a plant just left, in place of an earlier one.</summary>
    internal void Open(string id, double nowMs)
    {
        if (_hollows.Remove(id, out var old)) drop(old);
        var hollow = Hollows.All[id];
        var drawn = _hollows[id] = drawHollow(hollow);
        regrow(drawn, (float)WorldRootHollows.Bare(hollow, nowMs));
    }

    /// <summary>Takes the soil a shared record keeps and draws it when it is new.</summary>
    internal void Record(WorldRelocation record, double nowMs)
    {
        if (Hollows.Record(record)) Open(record.Id, nowMs);
    }

    /// <summary>The plant is back in the ground: neither its bare soil nor its clod is shown.</summary>
    internal void Close(string id)
    {
        if (_hollows.Remove(id, out var hollow)) drop(hollow);
        if (_clods.Remove(id, out var clod)) drop(clod);
    }

    /// <summary>The grass takes the bare soil back with world time.</summary>
    internal void Regrow(double nowMs)
    {
        foreach (var (id, drawn) in _hollows) regrow(drawn, (float)WorldRootHollows.Bare(Hollows.All[id], nowMs));
    }

    /// <summary>Keeps the clod under its plant; nothing for a plant in the ground or an object without roots.</summary>
    internal void Follow<TSet>(WorldCarryItem<TSet> item) where TSet : WorldScatterSet
    {
        if (item.Clod is not { } clod) return;
        if (!_clods.TryGetValue(item.Id, out var drawn)) drawn = _clods[item.Id] = drawClod(clod.HalfSize);
        place(drawn, clod.Centre, clod.Shown);
    }
}
