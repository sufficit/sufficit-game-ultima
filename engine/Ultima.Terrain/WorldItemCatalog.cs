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

    /// <summary>
    /// The catalog the engine's rules read. This default is the engine's only reference to the garden's items;
    /// it goes away when the game becomes a project of its own and supplies its catalog at start.
    /// </summary>
    internal static WorldItemCatalog Current { get; } = WorldGardenItems.Create();

    internal WorldItem? Find(string id) => _items.GetValueOrDefault(id);
}
