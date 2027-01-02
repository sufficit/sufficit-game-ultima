namespace Ultima.Terrain;

/// <summary>
/// The mark under the pointer before a collection. It keeps what the view drew for it, one mark at a time: a new mark
/// takes the place of the former one.
/// </summary>
/// <param name="drop">Removes a mark the view drew.</param>
internal sealed class WorldCollectMarkLayer<T>(Action<T> drop) where T : class
{
    private T? _drawn;

    /// <summary>The name of the marked object, or null with a ring on the soil or no mark.</summary>
    internal string? Object { get; private set; }

    /// <summary>The ring on the soil, or null with a marked object or no mark.</summary>
    internal WorldCollectPreview? Ring { get; private set; }

    /// <summary>Keeps the mark the view just drew and removes the former one.</summary>
    internal void Show(WorldCollectPreview mark, string? name, T drawn)
    {
        Clear();
        _drawn = drawn;
        if (mark.Ring) Ring = mark;
        else Object = name;
    }

    /// <summary>Removes the mark, as when the pointer leaves or the tool changes.</summary>
    internal void Clear()
    {
        if (_drawn is { } former) drop(former);
        (_drawn, Object, Ring) = (null, null, null);
    }
}
