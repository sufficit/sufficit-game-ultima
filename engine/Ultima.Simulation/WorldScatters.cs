using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// Every scattered copy of the garden, with what the players collected or carried elsewhere. It decides which copies
/// are still there and which block the player. It uses no renderer type; a view chooses the set it draws.
/// </summary>
internal sealed class WorldScatters<TSet> where TSet : WorldScatterSet
{
    /// <summary>The planted sets, in planting order. Add to it only through <see cref="Add"/>.</summary>
    internal List<TSet> All { get; } = [];

    /// <summary>Resource ids the world already gave, scattered or not (placed objects and water use it too).</summary>
    internal HashSet<string> Collected { get; } = new(StringComparer.Ordinal);

    /// <summary>The latest place of each copy the players carried elsewhere, by resource id.</summary>
    internal Dictionary<string, (Vector3 Translation, Quaternion Rotation)> Relocations { get; } = new(StringComparer.Ordinal);

    internal int Count => All.Sum(set => set.Count);
    internal int Hidden => All.Sum(set => set.Hidden);

    /// <summary>Adds a planted set. The map may have arrived first: its moved copies start where the players left them.</summary>
    internal void Add(TSet set, Func<double, double, double> height, WorldEditJournal edits)
    {
        set.Ground(height);
        foreach (var (id, place) in Relocations) set.Relocate(id, place.Translation, place.Rotation);
        set.Settle(height);
        Refresh(set, edits);
        All.Add(set);
    }

    /// <summary>Stands a copy at its recorded place, when its set is already planted.</summary>
    internal void Relocate(string id, Vector3 translation, Quaternion rotation)
    {
        foreach (var set in All)
            if (set.Relocate(id, translation, rotation)) break;
    }

    /// <summary>Applies the reshaped ground, the excavations and the collected ids to every copy.</summary>
    internal void Refresh(Func<double, double, double> height, WorldEditJournal edits)
    {
        foreach (var set in All)
        {
            set.Ground(height);
            Refresh(set, edits);
        }
    }

    /// <summary>Lists what blocks the player, except the copy being carried.</summary>
    internal void AddTo(PlayerObstacles obstacles, TSet? carriedSet = null, int carried = -1)
    {
        foreach (var set in All) obstacles.Add(set, ReferenceEquals(set, carriedSet) ? carried : -1);
    }

    // A copy is gone inside an excavation or once collected. A copy a player put down stays, even over an excavation.
    private void Refresh(TSet set, WorldEditJournal edits) =>
        set.Refresh((x, z, id, moved) => Collected.Contains(id) || !moved && edits.CutsScenery(x, z));
}
