using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>A garden scatter with one stable renderer index and resource id per copy.</summary>
internal sealed class GraphicsScatterSet(string idPrefix, string asset, Vector3[] translations, Quaternion[] rotations, Vector3[] scales,
    ObstacleShape? shape = null, double radius = 0, ObstacleShape? cameraShape = null)
{
    internal string Asset { get; } = asset;
    internal NodeInstances Current { get; } = new(translations, rotations, scales);
    internal int Hidden { get; private set; }

    /// <summary>What blocks the player at each copy, or null when the copies are walked through.</summary>
    internal ObstacleShape? Shape { get; } = shape;

    /// <summary>What stops the camera when it is less than <see cref="Shape"/>: a pine's trunk without its crown.</summary>
    internal ObstacleShape? CameraShape { get; } = cameraShape;

    /// <summary>Radius of a round blocker per unit of scale, or 0 to follow the shape's footprint.</summary>
    internal double Radius { get; } = radius;

    internal string ResourceId(int index) => idPrefix + index;

    /// <summary>The copy with this resource id, or -1 when the id belongs to another set.</summary>
    internal int IndexOf(string id) => id.StartsWith(idPrefix, StringComparison.Ordinal) &&
        int.TryParse(id.AsSpan(idPrefix.Length), System.Globalization.NumberStyles.None,
            System.Globalization.CultureInfo.InvariantCulture, out var index) && index < Current.Count ? index : -1;

    internal bool IsMoved(int index) => _moved.Contains(index);

    /// <summary>Stands a copy at a place; <paramref name="moved"/> tells whether a player put it there.</summary>
    internal void Place(int index, Vector3 translation, Quaternion rotation, bool moved)
    {
        if (moved) _moved.Add(index);
        else _moved.Remove(index);
        if (Current.Translation(index) != translation || Current.Rotation(index) != rotation)
            Current.Set(index, translation, rotation, Current.Scale(index));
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
    /// each copy stands; later ones move it up or down with the ground. A copy a player put down keeps its place.
    /// </summary>
    internal void Ground(Func<double, double, double> height)
    {
        var planting = _lifts is null;
        var lifts = _lifts ??= new double[Current.Count];
        for (var i = 0; i < lifts.Length; i++)
        {
            var place = Current.Translation(i);
            if (planting) lifts[i] = place.Y - height(place.X, -place.Z);
            else if (!_moved.Contains(i))
                Place(i, place with { Y = (float)(height(place.X, -place.Z) + lifts[i]) }, Current.Rotation(i), false);
        }
    }

    // Copies the rules hide, and copies another node draws bent in their place (GraphicsShrubContact).
    private readonly bool[] _cut = new bool[translations.Length];
    private readonly HashSet<int> _bent = [];

    /// <summary>Whether the copy is in the garden, drawn here or bent by a body.</summary>
    internal bool IsShown(int index) => !_cut[index];

    /// <summary>Leaves the drawing of a copy to its bent double, or takes it back.</summary>
    internal void Bend(int index, bool bent)
    {
        if (bent) _bent.Add(index);
        else _bent.Remove(index);
        Current.SetVisible(index, !bent && !_cut[index]);
    }

    // The renderer may already be encoding these indices when the shared map arrives.
    // Visibility applies to drawing, shadows and picking without replacing the instance buffer.
    // hidden receives the copy's engine x and z, its resource id and whether a player moved it.
    internal void Refresh(Func<double, double, string, bool, bool> hidden)
    {
        var count = 0;
        for (var i = 0; i < Current.Count; i++)
        {
            var position = Current.Translation(i);
            var hide = hidden(position.X, -position.Z, ResourceId(i), _moved.Contains(i));
            _cut[i] = hide;
            Current.SetVisible(i, !hide && !_bent.Contains(i));
            if (hide) count++;
        }
        Hidden = count;
    }
}
