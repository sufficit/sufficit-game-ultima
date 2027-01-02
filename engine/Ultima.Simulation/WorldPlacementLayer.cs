using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The objects placed on the map as shown. It keeps what the view drew for each one and decides which to stand, hide,
/// move or drop; the view only does so. Renderer axes, as <see cref="WorldPlacedObject"/>.
/// </summary>
/// <param name="placed">The objects on the map.</param>
/// <param name="stand">Puts what was drawn at its object's place, turn, size and visibility.</param>
/// <param name="move">Moves and turns what was drawn.</param>
/// <param name="show">Shows or hides what was drawn.</param>
/// <param name="drop">Removes what was drawn.</param>
internal sealed class WorldPlacementLayer<T>(WorldPlacedObjects placed, Action<T, WorldPlacedObject> stand,
    Action<T, Vector3, Quaternion> move, Action<T, bool> show, Action<T> drop) where T : class
{
    private readonly Dictionary<string, T> _drawn = new(StringComparer.Ordinal);

    /// <summary>What the view drew for each object, by uid.</summary>
    internal IReadOnlyDictionary<string, T> Drawn => _drawn;

    /// <summary>Takes in what the view drew for an object on the map, in place of an earlier drawing, and stands it.</summary>
    internal void Add(string uid, T drawn)
    {
        if (_drawn.Remove(uid, out var old)) drop(old);
        _drawn[uid] = drawn;
        stand(drawn, placed.All[uid]);
    }

    /// <summary>Another map replaced the objects: nothing of the former one stays drawn.</summary>
    internal void Clear()
    {
        foreach (var drawn in _drawn.Values) drop(drawn);
        _drawn.Clear();
    }

    /// <summary>A collected object stays in the map until the server removes it; meanwhile it is not shown.</summary>
    internal void Hide(IReadOnlySet<string> collected)
    {
        placed.Refresh(collected);
        foreach (var (uid, drawn) in _drawn) show(drawn, placed.All[uid].Shown);
    }

    /// <summary>Objects without a height of their own stand on the ground, also after it is reshaped.</summary>
    internal void Ground(Func<double, double, double> height)
    {
        foreach (var (uid, drawn) in _drawn)
        {
            var item = placed.All[uid];
            if (item.Ground(height)) move(drawn, item.Translation, item.Rotation);
        }
    }

    /// <summary>Moves the placed koi to where they swim at a time in milliseconds (<see cref="WorldKoiSwim.Place"/>).</summary>
    internal void Swim(double milliseconds)
    {
        foreach (var (uid, drawn) in _drawn)
            if (placed.All.TryGetValue(uid, out var item) && WorldKoiSwim.Place(item, milliseconds) is { } swim)
                move(drawn, swim.Translation, swim.Rotation);
    }
}
