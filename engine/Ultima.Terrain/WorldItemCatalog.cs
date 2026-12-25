namespace Ultima.Terrain;

/// <summary>The items of one game, by id. Reading an item reserves no memory.</summary>
internal sealed class WorldItemCatalog
{
    private readonly Dictionary<string, WorldItem> _items = new(StringComparer.Ordinal);

    /// <exception cref="ArgumentException">Two items share an id.</exception>
    internal WorldItemCatalog(params WorldItem[] items)
    {
        foreach (var item in items) _items.Add(item.Id, item);
    }

    /// <summary>The catalog the engine's rules read.</summary>
    internal static WorldItemCatalog Current => WorldContent.Current.Items;

    internal WorldItem? Find(string id) => _items.GetValueOrDefault(id);
}
