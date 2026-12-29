namespace Ultima.Terrain;

/// <summary>The objects placed on the map, by uid. It uses no renderer type; a view draws each one where it stands.</summary>
internal sealed class WorldPlacedObjects
{
    private readonly Dictionary<string, WorldPlacedObject> _objects = new(StringComparer.Ordinal);

    internal IReadOnlyDictionary<string, WorldPlacedObject> All => _objects;

    internal void Clear() => _objects.Clear();

    internal void Set(string uid, WorldPlacedObject placed) => _objects[uid] = placed;

    /// <summary>Shows every object except the collected ones (resource id "placed:" plus the uid).</summary>
    internal void Refresh(IReadOnlySet<string> collected)
    {
        foreach (var (uid, placed) in _objects) placed.Shown = !collected.Contains("placed:" + uid);
    }

    /// <summary>Adds the objects in the garden that block the player.</summary>
    internal void AddTo(PlayerObstacles obstacles)
    {
        foreach (var placed in _objects.Values)
            if (placed.Shown && placed.Shape is { } shape)
                obstacles.Add(placed.Asset, shape, null, 0, placed.Translation, placed.Rotation, placed.Scale);
    }
}
