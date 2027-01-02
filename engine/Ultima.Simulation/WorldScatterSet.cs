using System.Numerics;

namespace Ultima.Terrain;

/// <summary>
/// The copies of one scattered garden asset: where each stands, whether it is still in the garden and what it blocks.
/// It uses no renderer type; a view derives from it to draw the copies (renderer axes, Z mirrored).
/// </summary>
internal class WorldScatterSet(string idPrefix, string asset, Vector3[] translations, Quaternion[] rotations, Vector3[] scales,
    ObstacleShape? shape = null, double radius = 0, ObstacleShape? cameraShape = null, double foot = 0)
{
    private readonly Vector3[] _translations = [.. translations];

    // Empty rotations or scales mean upright copies of the asset's own size, as in the renderer's instance buffer.
    private readonly Quaternion[] _rotations = rotations.Length == 0
        ? [.. Enumerable.Repeat(Quaternion.Identity, translations.Length)] : Array.ConvertAll(rotations, Quaternion.Normalize);
    private readonly Vector3[] _scales = scales.Length == 0
        ? [.. Enumerable.Repeat(Vector3.One, translations.Length)] : [.. scales];

    internal string Asset { get; } = asset;
    internal int Count => _translations.Length;
    internal int Hidden { get; private set; }

    internal Vector3 Translation(int index) => _translations[index];
    internal Quaternion Rotation(int index) => _rotations[index];
    internal Vector3 Scale(int index) => _scales[index];

    /// <summary>What blocks the player at each copy, or null when the copies are walked through.</summary>
    internal ObstacleShape? Shape { get; } = shape;

    /// <summary>What stops the camera when it is less than <see cref="Shape"/>: a pine's trunk without its crown.</summary>
    internal ObstacleShape? CameraShape { get; } = cameraShape;

    /// <summary>Radius of a round blocker per unit of scale, or 0 to follow the shape's footprint.</summary>
    internal double Radius { get; } = radius;

    /// <summary>The points of each part of the model, which give the measures a copy is lifted with.</summary>
    internal IEnumerable<IEnumerable<Vector3>>? Parts { private get; init; }

    private WorldCarryShape? _carryShape;

    /// <summary>The model's measures, taken on the first request; null without any point.</summary>
    internal WorldCarryShape? CarryShape => _carryShape ??= Parts is null ? null : WorldCarryShape.Measure(Parts);

    internal string ResourceId(int index) => idPrefix + index;

    /// <summary>The copy with this resource id, or -1 when the id belongs to another set.</summary>
    internal int IndexOf(string id) => id.StartsWith(idPrefix, StringComparison.Ordinal) &&
        int.TryParse(id.AsSpan(idPrefix.Length), System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out var index) && index < Count ? index : -1;

    internal bool IsMoved(int index) => _moved.Contains(index);

    /// <summary>Stands a copy at a place; <paramref name="moved"/> tells whether a player put it there.</summary>
    internal void Place(int index, Vector3 translation, Quaternion rotation, bool moved)
    {
        if (moved) _moved.Add(index);
        else _moved.Remove(index);
        if (_translations[index] != translation || _rotations[index] != rotation)
            Set(index, translation, rotation);
    }

    // Copies a player put down elsewhere. They no longer stand where the scatter planted them.
    private readonly HashSet<int> _moved = [];

    /// <summary>Copies standing where a player put them, for the measurement probe.</summary>
    internal int Moved => _moved.Count;

    /// <summary>
    /// Stands the copy with this resource id at a new place, keeping its index, id and scale. Returns false when the
    /// id belongs to another set.
    /// </summary>
    internal bool Relocate(string id, Vector3 translation, Quaternion rotation)
    {
        var index = IndexOf(id);
        if (index < 0) return false;
        Place(index, translation, rotation, true);
        return true;
    }

    // How far each copy stands above the ground it was planted on (a sink is negative).
    private double[]? _lifts;

    /// <summary>
    /// Keeps the planted copies on the ground when it is reshaped. The first call, right after planting, remembers how
    /// each copy stands; later ones move it up or down with the ground. A copy a player put down only settles (see Settle).
    /// Copies with a foot rest on the lowest ground under it, never above, so a slope shows no gap on its low side.
    /// </summary>
    internal void Ground(Func<double, double, double> height)
    {
        var planting = _lifts is null;
        var lifts = _lifts ??= new double[Count];
        for (var i = 0; i < lifts.Length; i++)
        {
            var place = Translation(i);
            if (planting)
            {
                lifts[i] = place.Y - height(place.X, -place.Z);
                if (foot <= 0) continue;
                lifts[i] = Math.Min(lifts[i], 0);
            }
            if (!_moved.Contains(i))
                Place(i, place with { Y = (float)(Lowest(height, place.X, -place.Z, foot * Scale(i).X) + lifts[i]) },
                    Rotation(i), false);
        }
        Settle(height);
    }

    /// <summary>
    /// Lowers the copies a player put down onto the lowest ground under their foot. They are recorded at the highest
    /// ground under them, which leaves a gap on a slope. A copy well above the ground, or below it in a tunnel, stays.
    /// </summary>
    internal void Settle(Func<double, double, double> height)
    {
        if (foot <= 0) return;
        foreach (var i in _moved)
        {
            var place = Translation(i);
            var ground = (float)Lowest(height, place.X, -place.Z, foot * Scale(i).X);
            if (place.Y > ground && place.Y - ground <= LargestSettle)
                Set(i, place with { Y = ground }, _rotations[i]);
        }
    }

    // A little more than the unevenness WorldCarry.DropHeight accepts under an object.
    private const float LargestSettle = .3f;

    // The lowest ground at a point and on a circle around it.
    internal static double Lowest(Func<double, double, double> height, double x, double z, double reach)
    {
        var lowest = height(x, z);
        if (reach <= 0) return lowest;
        for (var i = 0; i < 8; i++)
        {
            var (sin, cos) = Math.SinCos(i * Math.PI / 4);
            lowest = Math.Min(lowest, height(x + cos * reach, z + sin * reach));
        }
        return lowest;
    }

    // Copies the rules hide: collected, or inside an excavation.
    private readonly bool[] _cut = new bool[translations.Length];

    /// <summary>Whether the copy is in the garden.</summary>
    internal bool IsShown(int index) => !_cut[index];

    // hidden receives the copy's engine x and z, its resource id and whether a player moved it.
    internal void Refresh(Func<double, double, string, bool, bool> hidden)
    {
        var count = 0;
        for (var i = 0; i < Count; i++)
        {
            var position = _translations[i];
            _cut[i] = hidden(position.X, -position.Z, ResourceId(i), _moved.Contains(i));
            OnShown(i);
            if (_cut[i]) count++;
        }
        Hidden = count;
    }

    private void Set(int index, Vector3 translation, Quaternion rotation)
    {
        (_translations[index], _rotations[index]) = (translation, rotation);
        OnPlaced(index);
    }

    /// <summary>The copy stands at a new place.</summary>
    protected virtual void OnPlaced(int index) { }

    /// <summary>The rules decided again whether the copy is in the garden.</summary>
    protected virtual void OnShown(int index) { }
}
