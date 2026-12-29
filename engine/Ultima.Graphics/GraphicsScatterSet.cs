using System.Numerics;
using Sufficit.Graphics;

namespace Ultima.Terrain.Graphics;

/// <summary>A garden scatter with one stable renderer index and resource id per copy.</summary>
internal sealed class GraphicsScatterSet(string idPrefix, string asset, Vector3[] translations, Quaternion[] rotations, Vector3[] scales,
    ObstacleShape? shape = null, double radius = 0, ObstacleShape? cameraShape = null, double foot = 0)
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
    /// each copy stands; later ones move it up or down with the ground. A copy a player put down only settles (see Settle).
    /// Copies with a foot rest on the lowest ground under it, never above, so a slope shows no gap on its low side.
    /// </summary>
    internal void Ground(Func<double, double, double> height)
    {
        var planting = _lifts is null;
        var lifts = _lifts ??= new double[Current.Count];
        for (var i = 0; i < lifts.Length; i++)
        {
            var place = Current.Translation(i);
            if (planting)
            {
                lifts[i] = place.Y - height(place.X, -place.Z);
                if (foot <= 0) continue;
                lifts[i] = Math.Min(lifts[i], 0);
            }
            if (!_moved.Contains(i))
                Place(i, place with { Y = (float)(Lowest(height, place.X, -place.Z, foot * Current.Scale(i).X) + lifts[i]) },
                    Current.Rotation(i), false);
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
            var place = Current.Translation(i);
            var ground = (float)Lowest(height, place.X, -place.Z, foot * Current.Scale(i).X);
            if (place.Y > ground && place.Y - ground <= LargestSettle)
                Current.Set(i, place with { Y = ground }, Current.Rotation(i), Current.Scale(i));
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

    // Wide or lying objects would be buried on a slope if their whole length counted.
    private const float LargestFoot = .25f;

    /// <summary>
    /// How far a prototype reaches from its origin where it touches the ground (its lowest twentieth), up to 25 cm.
    /// </summary>
    internal static double FootOf(Mesh mesh)
    {
        float bottom = float.PositiveInfinity, top = float.NegativeInfinity, foot = 0;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions) (bottom, top) = (Math.Min(bottom, point.Y), Math.Max(top, point.Y));
        var limit = bottom + (top - bottom) * .05f;
        foreach (var primitive in mesh.Primitives)
            foreach (var point in primitive.Positions)
                if (point.Y <= limit) foot = Math.Max(foot, new Vector2(point.X, point.Z).Length());
        return Math.Min(foot, LargestFoot);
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
