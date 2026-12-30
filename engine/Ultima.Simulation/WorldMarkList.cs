namespace Ultima.Terrain;

/// <summary>
/// The marks a view shows, against the whole list the server sends each time: it says which are new or different and
/// which left. It uses no renderer type.
/// </summary>
internal sealed class WorldMarkList<TKey, TMark>(Func<TMark, TKey> keyOf) where TKey : notnull
{
    private readonly Dictionary<TKey, TMark> _marks = [];

    /// <summary>Takes the new list. Marks equal to the ones already shown are in neither answer.</summary>
    internal (List<TMark> Changed, List<TKey> Gone) Update(IEnumerable<TMark> marks)
    {
        var changed = new List<TMark>();
        var remaining = new HashSet<TKey>(_marks.Keys);
        foreach (var mark in marks)
        {
            var key = keyOf(mark);
            remaining.Remove(key);
            if (_marks.TryGetValue(key, out var current) && EqualityComparer<TMark>.Default.Equals(current, mark)) continue;
            _marks[key] = mark;
            changed.Add(mark);
        }
        foreach (var key in remaining) _marks.Remove(key);
        return (changed, [.. remaining]);
    }
}
