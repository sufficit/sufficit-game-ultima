namespace Ultima.Terrain;

/// <summary>The objects placed on the map, by uid. It uses no renderer type; a view draws each one where it stands.</summary>
internal sealed class WorldPlacedObjects
{
    private readonly Dictionary<string, WorldPlacedObject> _objects = new(StringComparer.Ordinal);

    internal IReadOnlyDictionary<string, WorldPlacedObject> All => _objects;

    /// <summary>Goes through the objects without allocating, for the work of every frame.</summary>
    internal Dictionary<string, WorldPlacedObject>.Enumerator GetEnumerator() => _objects.GetEnumerator();

    private int _revision;

    /// <summary>Starts placing a map; the ones still being placed are no longer current.</summary>
    internal WorldPlacementTurn Begin() => new(++_revision, _objects.Count == 0);

    /// <summary>Whether no newer map arrived since this one started.</summary>
    internal bool IsCurrent(WorldPlacementTurn turn) => turn.Revision == _revision;

    /// <summary>The map's models are loaded: a replacement drops the old set, filling keeps what it placed.</summary>
    internal void Finish(WorldPlacementTurn turn)
    {
        if (!turn.Filling) _objects.Clear();
    }

    internal void Set(string uid, WorldPlacedObject placed) => _objects[uid] = placed;

    /// <summary>The asset of an object on the map, or null when it is not there.</summary>
    internal string? Asset(string uid) => _objects.TryGetValue(uid, out var placed) ? placed.Asset : null;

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
