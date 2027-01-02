using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;

namespace Ultima.Terrain;

/// <summary>
/// Every scattered copy of the garden, with what the players collected or carried elsewhere. It decides which copies
/// are still there and which block the player. It uses no renderer type; a view chooses the set it draws.
/// </summary>
internal sealed class WorldScatters<TSet> where TSet : WorldScatterSet
{
    private readonly Dictionary<string, double[]> _first = new(StringComparer.Ordinal);

    /// <summary>The planted sets, in planting order. Add to it only through <see cref="Add"/>.</summary>
    internal List<TSet> All { get; } = [];

    /// <summary>Resource ids the world already gave, scattered or not (placed objects and water use it too).</summary>
    internal HashSet<string> Collected { get; } = new(StringComparer.Ordinal);

    /// <summary>The latest place of each copy the players carried elsewhere, by resource id.</summary>
    internal Dictionary<string, (Vector3 Translation, Quaternion Rotation)> Relocations { get; } = new(StringComparer.Ordinal);

    /// <summary>The planted copies among those the players carried elsewhere; the others still wait for their model.</summary>
    internal IEnumerable<(TSet Set, int Index)> Moved()
    {
        foreach (var id in Relocations.Keys)
        {
            foreach (var set in All)
            {
                var index = set.IndexOf(id);
                if (index < 0) continue;
                yield return (set, index);
                break;
            }
        }
    }

    internal int Count => All.Sum(set => set.Count);
    internal int Hidden => All.Sum(set => set.Hidden);

    /// <summary>Adds the set of a model's copies and remembers where its first copy was planned, under <paramref name="key"/>.</summary>
    internal void Add(string key, WorldScatterCopies copies, TSet set, Func<double, double, double> height, WorldEditJournal edits)
    {
        if (copies.Count > 0) _first[key] = copies.First;
        Add(set, height, edits);
    }

    /// <summary>{key: [x, y, z, scale, scale y, yaw]} of each model's first copy as planned, in engine axes, for parity tests.</summary>
    internal string FirstJson()
    {
        var json = new StringBuilder("{");
        foreach (var (key, values) in _first)
        {
            if (json.Length > 1) json.Append(',');
            json.Append('"').Append(JsonEncodedText.Encode(key)).Append("\":[")
                .AppendJoin(',', values.Select(v => v.ToString("0.#####", CultureInfo.InvariantCulture))).Append(']');
        }
        return json.Append('}').ToString();
    }

    /// <summary>Adds a planted set. The map may have arrived first: its moved copies start where the players left them.</summary>
    internal void Add(TSet set, Func<double, double, double> height, WorldEditJournal edits)
    {
        set.Ground(height);
        foreach (var (id, place) in Relocations) set.Relocate(id, place.Translation, place.Rotation);
        set.Settle(height);
        Refresh(set, edits);
        All.Add(set);
    }

    /// <summary>
    /// Remembers a server record, as the copy's model may still be loading, and moves the copy there. The copy in the
    /// player's hands stays until it is put down.
    /// </summary>
    internal void Record(WorldRelocation record, string? carriedId)
    {
        var place = (Translation: new Vector3((float)record.X, (float)record.Y, (float)-record.Z),
            Rotation: Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)-record.Yaw));
        Relocations[record.Id] = place;
        if (record.Id != carriedId) Relocate(record.Id, place.Translation, place.Rotation);
    }

    /// <summary>Stands a copy at its recorded place, when its set is already planted.</summary>
    internal void Relocate(string id, Vector3 translation, Quaternion rotation)
    {
        foreach (var set in All)
            if (set.Relocate(id, translation, rotation)) break;
    }

    /// <summary>Leaves a carried copy at an engine place and turn, and records it as the copy's latest place.</summary>
    internal void PutDown(WorldCarryItem<TSet> item, double x, double y, double z, double yaw)
        => Relocations[item.Id] = item.Stand(x, y, z, yaw);

    /// <summary>
    /// Lets a dragged copy rest where it is. Returns whether the drag moved it, so the other players must know; if not,
    /// the copy takes the place another player may have given it meanwhile.
    /// </summary>
    internal bool Release(WorldCarryItem<TSet> item, PlayerDrag drag)
    {
        if (drag.Moved)
        {
            drag.Follow(item);
            drag.Settle();
            PutDown(item, drag.X, drag.Y, drag.Z, drag.Yaw);
            return true;
        }
        if (Relocations.TryGetValue(item.Id, out var shared)) item.Set.Place(item.Index, shared.Translation, shared.Rotation, true);
        return false;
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
