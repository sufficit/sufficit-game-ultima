namespace Ultima.Terrain;

/// <summary>The items of one game, by id. Reading an item reserves no memory.</summary>
public sealed class WorldItemCatalog
{
    private readonly Dictionary<string, WorldItem> _items = new(StringComparer.Ordinal);

    /// <exception cref="ArgumentException">Two items share an id.</exception>
    public WorldItemCatalog(params WorldItem[] items)
    {
        foreach (var item in items) _items.Add(item.Id, item);
    }

    /// <summary>The catalog the engine's rules read.</summary>
    internal static WorldItemCatalog Current => WorldContent.Current.Items;

    /// <summary>A copy of this catalog where <paramref name="items"/> replace those with their ids or join them.</summary>
    internal WorldItemCatalog With(IEnumerable<WorldItem> items)
    {
        var copy = new WorldItemCatalog([.. _items.Values]);
        foreach (var item in items) copy._items[item.Id] = item;
        return copy;
    }

    internal WorldItem? Find(string id) => _items.GetValueOrDefault(id);
}
