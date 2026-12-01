namespace Ultima.Rules;

/// <summary>
/// Which world map revision the renderer shows, so snapshots and placement updates apply in order (moved from
/// live.js). Shared by the live session and the Guardian workshop; one per page.
/// </summary>
public sealed class MapRevisionGate
{
    private long _current = -1;

    /// <summary>The revision shown, or -1 before the first map.</summary>
    public long Current => _current;

    /// <summary>A new session starts without a map.</summary>
    public void Reset() => _current = -1;

    /// <summary>A snapshot needs the full map unless it names a revision already shown.</summary>
    public bool NeedsMap(long? revision) => revision is not { } value || _current < 0 || value > _current;

    /// <summary>Whether <paramref name="revision"/> is the revision shown (then the snapshot's jobs still apply).</summary>
    public bool Shows(long? revision) => revision is { } value && _current >= 0 && value == _current;

    /// <summary>
    /// Decides a placement update with revision <paramref name="revision"/>: already shown, the next one (reserved, so a
    /// map arriving meanwhile cannot revert it), or out of order (the caller reloads the map).
    /// </summary>
    public MapUpdate Reserve(long? revision)
    {
        if (revision is not { } value || value < 0 || _current < 0) return MapUpdate.Reload;
        if (value <= _current) return MapUpdate.Shown;
        if (value != _current + 1) return MapUpdate.Reload;
        _current = value;
        return MapUpdate.Apply;
    }

    /// <summary>Gives a reserved revision back after the renderer failed to apply it.</summary>
    public void Release(long revision)
    {
        if (_current == revision) _current = revision - 1;
    }

    /// <summary>Accepts a full map unless it is older than the revision shown; maps without a revision always apply.</summary>
    public bool Accept(long? revision)
    {
        if (revision is not { } value) return true;
        if (value < _current) return false;
        _current = value;
        return true;
    }
}
